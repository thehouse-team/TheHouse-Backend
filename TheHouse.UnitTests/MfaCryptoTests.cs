using System.Security.Cryptography;
using System.Text;
using TheHouse.Application.Common;
using TheHouse.Domain.Entities;

namespace TheHouse.UnitTests;

// NV-27 T01/T06: TOTP con los vectores oficiales del RFC 6238, códigos de
// recuperación, cifrado ligado al usuario y cadena de la bitácora.
public sealed class MfaCryptoTests
{
    private static readonly byte[] RfcSecret = Encoding.ASCII.GetBytes("12345678901234567890");

    [Theory]
    [InlineData(59L, "94287082")]
    [InlineData(1111111109L, "07081804")]
    [InlineData(1111111111L, "14050471")]
    [InlineData(1234567890L, "89005924")]
    [InlineData(2000000000L, "69279037")]
    [InlineData(20000000000L, "65353130")]
    public void Totp_matches_the_rfc_6238_sha1_vectors(long unixTime, string expected) =>
        Assert.Equal(expected, Totp.Code(RfcSecret, unixTime / Totp.PeriodSeconds, digits: 8));

    [Fact]
    public void Totp_accepts_one_period_of_drift_and_never_the_same_code_twice()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        var step = Totp.StepOf(now);
        Assert.Equal(step, Totp.Verify(RfcSecret, Totp.Code(RfcSecret, step), now, lastUsedStep: 0));
        Assert.Equal(step - 1, Totp.Verify(RfcSecret, Totp.Code(RfcSecret, step - 1), now, 0));
        Assert.Equal(step + 1, Totp.Verify(RfcSecret, Totp.Code(RfcSecret, step + 1), now, 0));
        Assert.Null(Totp.Verify(RfcSecret, Totp.Code(RfcSecret, step + 2), now, 0));
        Assert.Null(Totp.Verify(RfcSecret, Totp.Code(RfcSecret, step), now, lastUsedStep: step));
        Assert.Null(Totp.Verify(RfcSecret, "12345", now, 0));
        Assert.Null(Totp.Verify(RfcSecret, "12a456", now, 0));
        Assert.Null(Totp.Verify(RfcSecret, null, now, 0));
    }

    [Fact]
    public void Base32_and_otpauth_uri_follow_the_authenticator_format()
    {
        Assert.Equal("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", Totp.Base32(RfcSecret));
        var uri = Totp.OtpauthUri("TheHouse", "ana@example.com", RfcSecret);
        Assert.StartsWith("otpauth://totp/TheHouse:ana%40example.com?secret=GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ&issuer=TheHouse", uri);
        Assert.Contains("&algorithm=SHA1&digits=6&period=30", uri);
    }

    [Fact]
    public void Recovery_codes_are_unique_single_format_and_only_their_hash_is_kept()
    {
        var codes = RecoveryCodes.Generate();
        Assert.Equal(10, codes.Count);
        Assert.Equal(10, codes.Distinct().Count());
        Assert.All(codes, code => Assert.Matches("^[A-HJ-NP-Z2-9]{4}-[A-HJ-NP-Z2-9]{4}$", code));
        var stored = RecoveryCodes.Hash(codes[0]);
        Assert.DoesNotContain(codes[0], stored);
        Assert.True(RecoveryCodes.Matches(codes[0], stored));
        Assert.True(RecoveryCodes.Matches(codes[0].ToLowerInvariant().Replace("-", string.Empty), stored));
        Assert.False(RecoveryCodes.Matches(codes[1], stored));
    }

    [Fact]
    public void The_totp_secret_is_encrypted_and_bound_to_its_user()
    {
        var protector = new MfaSecretProtector(new MfaOptions { EncryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) });
        var secret = RandomNumberGenerator.GetBytes(20);
        var (cipher, nonce) = protector.Protect("user-a", secret);
        Assert.False(cipher.AsSpan(0, secret.Length).SequenceEqual(secret));
        Assert.Equal(secret, protector.Unprotect("user-a", cipher, nonce));
        Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect("user-b", cipher, nonce));
        Assert.Throws<DependencyUnavailableException>(() => new MfaSecretProtector(new MfaOptions()).Protect("user-a", secret));
        Assert.False(new MfaOptions { EncryptionKey = Convert.ToBase64String(new byte[16]) }.IsConfigured);
    }

    [Fact]
    public void The_audit_chain_detects_altered_deleted_and_inserted_events()
    {
        var chain = Chain(4);
        Assert.Null(AuditChain.FirstBroken(chain));

        var altered = chain.ToList();
        altered[2] = altered[2] with { Reason = "otro motivo" };
        Assert.Equal(3, AuditChain.FirstBroken(altered));

        var deleted = chain.Where(item => item.Sequence != 2).ToList();
        Assert.Equal(3, AuditChain.FirstBroken(deleted));

        var forged = chain.ToList();
        forged.Add(new AuditEvent("x", "intruso", "role.granted", "user", "u", "admin", chain[^1].CreatedAt, 5, chain[^1].Hash, new string('a', 64)));
        Assert.Equal(5, AuditChain.FirstBroken(forged));
    }

    private static List<AuditEvent> Chain(int count)
    {
        var events = new List<AuditEvent>();
        var previous = AuditChain.GenesisPrevHash;
        var at = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        for (long sequence = 1; sequence <= count; sequence++)
        {
            var hash = AuditChain.Hash(sequence, at, "admin", "building.approved", "building", $"b{sequence}", "ok", previous);
            events.Add(new AuditEvent($"e{sequence}", "admin", "building.approved", "building", $"b{sequence}", "ok", at, sequence, previous, hash));
            previous = hash;
            at = at.AddMinutes(1);
        }

        return events;
    }
}
