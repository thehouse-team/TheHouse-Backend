using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TheHouse.Application.Common;
using TheHouse.Domain.Entities;
using static TheHouse.IntegrationTests.UserResourceFactory;

namespace TheHouse.IntegrationTests;

// NV-27 T02/T03/T06/T08: MFA con TOTP de punta a punta, MFA obligatorio
// para el staff y bitácora encadenada, con el MFA del staff encendido.
public sealed class MfaHttpTests
{
    private const string Mfa = "/api/v1/users/me/mfa";
    private const string Login = "/api/v1/auth/login";
    private const string Verify = "/api/v1/auth/mfa/verify";

    [Fact]
    public async Task Enrollment_and_two_step_login_with_replay_protection_and_recovery_codes()
    {
        using var factory = new UserResourceFactory(requireStaffMfa: true);
        using var alice = await factory.ClientForAsync(AliceId);

        using (var wrong = await alice.PostAsJsonAsync($"{Mfa}/setup", new { password = "otra-contraseña-123" }))
        {
            await AssertCodeAsync(wrong, HttpStatusCode.Forbidden, "password_mismatch");
        }

        var secret = await SetupAsync(alice);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.PostAsJsonAsync($"{Mfa}/confirm", new { code = "000000" })).StatusCode);
        var now = DateTimeOffset.UtcNow;
        using var confirmed = await alice.PostAsJsonAsync($"{Mfa}/confirm", new { code = Totp.Code(secret, Totp.StepOf(now)) });
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        Assert.Contains("no-store", confirmed.Headers.CacheControl?.ToString());
        var recovery = JsonDocument.Parse(await confirmed.Content.ReadAsStringAsync()).RootElement.GetProperty("recoveryCodes").EnumerateArray().Select(code => code.GetString()!).ToArray();
        Assert.Equal(10, recovery.Length);
        var stored = factory.Mfa.Items[AliceId];
        Assert.DoesNotContain(recovery[0].Replace("-", string.Empty), string.Join("|", stored.RecoveryCodeHashes));
        Assert.False(stored.SecretCipher.AsSpan(0, secret.Length).SequenceEqual(secret));

        using (var status = await alice.GetAsync(Mfa))
        {
            var body = JsonDocument.Parse(await status.Content.ReadAsStringAsync()).RootElement;
            Assert.True(body.GetProperty("enabled").GetBoolean());
            Assert.Equal(10, body.GetProperty("recoveryCodesLeft").GetInt32());
            Assert.False(body.GetProperty("required").GetBoolean());
        }

        // Login: contraseña correcta → 202 con reto, sin tokens.
        using var client = factory.CreateHttpsClient();
        var token = await ChallengeAsync(client, "alice@example.com");

        // El mismo código de la confirmación ya no sirve (anti-repetición).
        await AssertCodeAsync(await client.PostAsJsonAsync(Verify, new { mfaToken = token, code = Totp.Code(secret, Totp.StepOf(now)) }), HttpStatusCode.BadRequest, "mfa_code_invalid");
        using var verified = await client.PostAsJsonAsync(Verify, new { mfaToken = token, code = Totp.Code(secret, Totp.StepOf(now) + 1) });
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        var tokens = JsonDocument.Parse(await verified.Content.ReadAsStringAsync()).RootElement;
        Assert.False(string.IsNullOrEmpty(tokens.GetProperty("accessToken").GetString()));
        Assert.False(string.IsNullOrEmpty(tokens.GetProperty("refreshToken").GetString()));
        Assert.Contains("mfa", Amr(tokens.GetProperty("accessToken").GetString()!));

        // El reto es de un solo uso.
        await AssertCodeAsync(await client.PostAsJsonAsync(Verify, new { mfaToken = token, code = "123456" }), HttpStatusCode.Unauthorized, "mfa_token_invalid");

        // Código de recuperación: sirve una vez.
        var second = await ChallengeAsync(client, "alice@example.com");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(Verify, new { mfaToken = second, recoveryCode = recovery[0] })).StatusCode);
        var third = await ChallengeAsync(client, "alice@example.com");
        await AssertCodeAsync(await client.PostAsJsonAsync(Verify, new { mfaToken = third, recoveryCode = recovery[0] }), HttpStatusCode.BadRequest, "mfa_code_invalid");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Verify, new { mfaToken = third, code = "123456", recoveryCode = recovery[1] })).StatusCode);
        Assert.Equal(9, factory.Mfa.Items[AliceId].RecoveryCodeHashes.Count);
        Assert.Contains(factory.Moderation.Audit, item => item.Action == "mfa.enabled" && item.TargetId == AliceId);

        // Ningún secreto, código ni reto en los logs.
        var logs = string.Join('|', factory.Logs);
        Assert.DoesNotContain(Totp.Base32(secret), logs);
        Assert.DoesNotContain(recovery[0], logs);
        Assert.DoesNotContain(token, logs);

        // Desactivar: contraseña y código. Los periodos ya usados no se aceptan
        // otra vez; se simula que pasaron 30 s desde el último código.
        factory.Mfa.Items[AliceId] = factory.Mfa.Items[AliceId] with { LastUsedStep = Totp.StepOf(DateTimeOffset.UtcNow) - 2 };
        using var disable = new HttpRequestMessage(HttpMethod.Delete, Mfa) { Content = JsonContent.Create(new { password = Password, code = Totp.Code(secret, Totp.StepOf(DateTimeOffset.UtcNow)) }) };
        Assert.Equal(HttpStatusCode.NoContent, (await alice.SendAsync(disable)).StatusCode);
        Assert.False(factory.Mfa.Items.ContainsKey(AliceId));
        using var plain = await factory.CreateHttpsClient().PostAsJsonAsync(Login, new { email = "alice@example.com", password = Password });
        Assert.Equal(HttpStatusCode.OK, plain.StatusCode);
    }

    [Fact]
    public async Task Wrong_codes_lock_the_second_step_and_bad_tokens_are_rejected()
    {
        using var factory = new UserResourceFactory(requireStaffMfa: true);
        using var alice = await factory.ClientForAsync(AliceId);
        var secret = await EnableAsync(alice);
        await AssertCodeAsync(await alice.PostAsJsonAsync($"{Mfa}/setup", new { password = Password }), HttpStatusCode.Conflict, "mfa_already_enabled");
        using var client = factory.CreateHttpsClient();

        await AssertCodeAsync(await client.PostAsJsonAsync(Verify, new { mfaToken = new string('a', 43), code = "123456" }), HttpStatusCode.Unauthorized, "mfa_token_invalid");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(Verify, new { mfaToken = "corto", code = "123456" })).StatusCode);

        // 4 códigos malos con un reto y el 5.º con otro: el usuario queda bloqueado.
        var first = await ChallengeAsync(client, "alice@example.com");
        for (var attempt = 0; attempt < 4; attempt++)
        {
            await AssertCodeAsync(await client.PostAsJsonAsync(Verify, new { mfaToken = first, code = "000000" }), HttpStatusCode.BadRequest, "mfa_code_invalid");
        }

        var locked = await ChallengeAsync(client, "alice@example.com");
        await AssertCodeAsync(await client.PostAsJsonAsync(Verify, new { mfaToken = locked, code = "000000" }), HttpStatusCode.BadRequest, "mfa_code_invalid");
        using var blocked = await client.PostAsJsonAsync(Verify, new { mfaToken = locked, code = Totp.Code(secret, Totp.StepOf(DateTimeOffset.UtcNow) + 1) });
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.NotNull(blocked.Headers.RetryAfter);
        Assert.Contains(factory.Moderation.Audit, item => item.Action == "mfa.locked");

        // Un reto vencido no sirve.
        factory.MfaChallenges.ExpireAll();
        await AssertCodeAsync(await client.PostAsJsonAsync(Verify, new { mfaToken = locked, code = "123456" }), HttpStatusCode.Unauthorized, "mfa_token_invalid");
    }

    [Fact]
    public async Task Staff_routes_require_a_multi_factor_session_and_refresh_keeps_it()
    {
        using var factory = new UserResourceFactory(requireStaffMfa: true);
        await factory.Moderation.GrantAsync(BobId, StaffRoles.Admin, "test", DateTimeOffset.UtcNow, CancellationToken.None);
        using var bob = await factory.ClientForAsync(BobId);
        using var carol = await factory.ClientForAsync(CarolId);

        await AssertCodeAsync(await bob.GetAsync("/api/v1/admin/audit"), HttpStatusCode.Forbidden, "mfa_required");
        await AssertCodeAsync(await bob.GetAsync("/api/v1/admin/buildings"), HttpStatusCode.Forbidden, "mfa_required");
        await AssertCodeAsync(await carol.GetAsync("/api/v1/admin/audit"), HttpStatusCode.Forbidden, "role_required");
        using (var status = await bob.GetAsync(Mfa))
        {
            Assert.True(JsonDocument.Parse(await status.Content.ReadAsStringAsync()).RootElement.GetProperty("required").GetBoolean());
        }

        var secret = await EnableAsync(bob);
        using var client = factory.CreateHttpsClient();
        var token = await ChallengeAsync(client, "bob@example.com");
        using var verified = await client.PostAsJsonAsync(Verify, new { mfaToken = token, code = Totp.Code(secret, Totp.StepOf(DateTimeOffset.UtcNow) + 1) });
        var tokens = JsonDocument.Parse(await verified.Content.ReadAsStringAsync()).RootElement;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("accessToken").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/admin/audit")).StatusCode);

        // El staff no puede desactivar su MFA.
        using var disable = new HttpRequestMessage(HttpMethod.Delete, Mfa) { Content = JsonContent.Create(new { password = Password, code = "123456" }) };
        await AssertCodeAsync(await client.SendAsync(disable), HttpStatusCode.Forbidden, "mfa_required_for_staff");

        // Refresh conserva `amr=mfa`.
        using var anonymous = factory.CreateHttpsClient();
        using var refreshed = await anonymous.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = tokens.GetProperty("refreshToken").GetString() });
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var access = JsonDocument.Parse(await refreshed.Content.ReadAsStringAsync()).RootElement.GetProperty("accessToken").GetString()!;
        Assert.Contains("mfa", Amr(access));
        anonymous.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", access);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync("/api/v1/admin/buildings")).StatusCode);
    }

    [Fact]
    public async Task Audit_chain_verifies_and_detects_tampering()
    {
        using var factory = new UserResourceFactory(requireStaffMfa: true);
        // Eventos anteriores a NV-27 (sin cadena): los sella el primer evento.
        factory.Moderation.Audit.Add(new AuditEvent("legacy-1", "cli", "role.granted", "user", BobId, "admin", DateTimeOffset.UtcNow.AddDays(-3)));
        await factory.Moderation.GrantAsync(BobId, StaffRoles.Admin, "test", DateTimeOffset.UtcNow, CancellationToken.None);
        using var bob = await factory.ClientForAsync(BobId);
        var secret = await EnableAsync(bob);
        using var admin = factory.CreateHttpsClient();
        var token = await ChallengeAsync(admin, "bob@example.com");
        var tokens = JsonDocument.Parse(await (await admin.PostAsJsonAsync(Verify, new { mfaToken = token, code = Totp.Code(secret, Totp.StepOf(DateTimeOffset.UtcNow) + 1) })).Content.ReadAsStringAsync()).RootElement;
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("accessToken").GetString());

        using (var ok = await admin.GetAsync("/api/v1/admin/audit/verify"))
        {
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
            var body = JsonDocument.Parse(await ok.Content.ReadAsStringAsync()).RootElement;
            Assert.True(body.GetProperty("verified").GetBoolean());
            Assert.True(body.GetProperty("events").GetInt64() >= 3);
            Assert.Equal(JsonValueKind.Null, body.GetProperty("brokenAtSequence").ValueKind);
        }

        var genesis = Assert.Single(factory.Moderation.Audit, item => item.Action == AuditChain.GenesisAction);
        Assert.Equal(1, genesis.Sequence);
        Assert.Equal("legacy_events=1", genesis.Reason);
        Assert.Equal("legacy-1", genesis.TargetId);

        // Alterar un evento encadenado rompe la cadena desde ese punto.
        var index = factory.Moderation.Audit.FindIndex(item => item.Action == "mfa.enabled");
        factory.Moderation.Audit[index] = factory.Moderation.Audit[index] with { ActorId = "otro" };
        using var broken = await admin.GetAsync("/api/v1/admin/audit/verify");
        var result = JsonDocument.Parse(await broken.Content.ReadAsStringAsync()).RootElement;
        Assert.False(result.GetProperty("verified").GetBoolean());
        Assert.Equal(factory.Moderation.Audit[index].Sequence, result.GetProperty("brokenAtSequence").GetInt64());
    }

    // --- Apoyo -------------------------------------------------------

    private static async Task<byte[]> SetupAsync(HttpClient client)
    {
        using var setup = await client.PostAsJsonAsync($"{Mfa}/setup", new { password = Password });
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        var body = JsonDocument.Parse(await setup.Content.ReadAsStringAsync()).RootElement;
        Assert.StartsWith("otpauth://totp/TheHouse:", body.GetProperty("otpauthUri").GetString());
        Assert.Equal(6, body.GetProperty("digits").GetInt32());
        return FromBase32(body.GetProperty("secret").GetString()!);
    }

    private static async Task<byte[]> EnableAsync(HttpClient client)
    {
        var secret = await SetupAsync(client);
        using var confirmed = await client.PostAsJsonAsync($"{Mfa}/confirm", new { code = Totp.Code(secret, Totp.StepOf(DateTimeOffset.UtcNow)) });
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        return secret;
    }

    private static async Task<string> ChallengeAsync(HttpClient client, string email)
    {
        using var login = await client.PostAsJsonAsync(Login, new { email, password = Password });
        Assert.Equal(HttpStatusCode.Accepted, login.StatusCode);
        var body = JsonDocument.Parse(await login.Content.ReadAsStringAsync()).RootElement;
        Assert.True(body.GetProperty("mfaRequired").GetBoolean());
        Assert.Equal(300, body.GetProperty("expiresIn").GetInt32());
        Assert.False(body.TryGetProperty("accessToken", out _));
        return body.GetProperty("mfaToken").GetString()!;
    }

    private static string[] Amr(string jwt)
    {
        var payload = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + ((4 - (payload.Length % 4)) % 4), '=');
        var claims = JsonDocument.Parse(Convert.FromBase64String(payload)).RootElement;
        return claims.TryGetProperty("amr", out var amr)
            ? amr.ValueKind == JsonValueKind.Array ? amr.EnumerateArray().Select(value => value.GetString()!).ToArray() : [amr.GetString()!]
            : [];
    }

    private static byte[] FromBase32(string value)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var output = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var c in value.TrimEnd('='))
        {
            buffer = (buffer << 5) | alphabet.IndexOf(c);
            bits += 5;
            if (bits >= 8)
            {
                output.Add((byte)(buffer >> (bits - 8)));
                bits -= 8;
            }
        }

        return output.ToArray();
    }

    private static async Task AssertCodeAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        using (response)
        {
            Assert.Equal(status, response.StatusCode);
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(code, document.RootElement.GetProperty("code").GetString());
        }
    }
}
