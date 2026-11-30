using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace TheHouse.Application.Common;

// NV-27: opciones del MFA. `EncryptionKey` (base64, 32 bytes) viene del
// secreto `mfa-encryption-key`; sin ella el MFA responde 503 y el staff sigue
// sin poder usar sus rutas (falla cerrado). `RequireForStaff` solo se apaga
// en pruebas: en Production siempre es true.
public sealed class MfaOptions
{
    public string? EncryptionKey { get; set; }

    public bool RequireForStaff { get; set; } = true;

    public string Issuer { get; set; } = "TheHouse";

    public bool IsConfigured => MfaSecretProtector.TryParseKey(EncryptionKey, out _);
}

// NV-27: TOTP según RFC 6238 (HMAC-SHA1, 6 dígitos, periodo de 30 s), el
// formato que leen Google Authenticator, Microsoft Authenticator y similares.
public static class Totp
{
    public const int Digits = 6;

    public const int PeriodSeconds = 30;

    public const int SecretBytes = 20;

    // Periodos aceptados alrededor del actual (desfase del reloj del teléfono).
    public const int Window = 1;

    public static long StepOf(DateTimeOffset at) => at.ToUnixTimeSeconds() / PeriodSeconds;

    public static string Code(byte[] secret, long step, int digits = Digits)
    {
        Span<byte> counter = stackalloc byte[8];
        for (var index = 7; index >= 0; index--)
        {
            counter[index] = (byte)(step & 0xFF);
            step >>= 8;
        }

        Span<byte> hash = stackalloc byte[20];
        HMACSHA1.HashData(secret, counter, hash);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        var modulo = (int)Math.Pow(10, digits);
        return (binary % modulo).ToString(CultureInfo.InvariantCulture).PadLeft(digits, '0');
    }

    // Devuelve el periodo del código si es válido y posterior a `lastUsedStep`
    // (anti-repetición); null si no. Comparación en tiempo constante.
    public static long? Verify(byte[] secret, string? code, DateTimeOffset now, long lastUsedStep)
    {
        if (code is null || code.Length != Digits || !code.All(char.IsAsciiDigit))
        {
            return null;
        }

        var current = StepOf(now);
        long? accepted = null;
        for (var step = current - Window; step <= current + Window; step++)
        {
            var expected = Encoding.ASCII.GetBytes(Code(secret, step));
            if (CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(code)) && step > lastUsedStep)
            {
                accepted ??= step;
            }
        }

        return accepted;
    }

    public static string OtpauthUri(string issuer, string account, byte[] secret) =>
        $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(account)}" +
        $"?secret={Base32(secret)}&issuer={Uri.EscapeDataString(issuer)}&algorithm=SHA1&digits={Digits}&period={PeriodSeconds}";

    public static string Base32(byte[] data)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var output = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bits = 0;
        foreach (var value in data)
        {
            buffer = (buffer << 8) | value;
            bits += 8;
            while (bits >= 5)
            {
                output.Append(alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }

        if (bits > 0)
        {
            output.Append(alphabet[(buffer << (5 - bits)) & 31]);
        }

        return output.ToString();
    }
}

// NV-27: cifra el secreto TOTP con AES-256-GCM. La llave se deriva con HKDF
// de `MfaOptions.EncryptionKey`, con el id del usuario como datos asociados:
// un secreto copiado a otra cuenta no se descifra.
public sealed class MfaSecretProtector(MfaOptions options)
{
    private static readonly byte[] Info = Encoding.ASCII.GetBytes("thehouse-mfa-totp-v1");

    public (byte[] Cipher, byte[] Nonce) Protect(string userId, byte[] secret)
    {
        using var aes = new AesGcm(Key(), 16);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var cipher = new byte[secret.Length + 16];
        aes.Encrypt(nonce, secret, cipher.AsSpan(0, secret.Length), cipher.AsSpan(secret.Length), Encoding.UTF8.GetBytes(userId));
        return (cipher, nonce);
    }

    public byte[] Unprotect(string userId, byte[] cipher, byte[] nonce)
    {
        using var aes = new AesGcm(Key(), 16);
        var plain = new byte[cipher.Length - 16];
        aes.Decrypt(nonce, cipher.AsSpan(0, plain.Length), cipher.AsSpan(plain.Length), plain, Encoding.UTF8.GetBytes(userId));
        return plain;
    }

    public static bool TryParseKey(string? value, out byte[] key)
    {
        key = [];
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        try
        {
            key = Convert.FromBase64String(value.Trim());
        }
        catch (FormatException)
        {
            return false;
        }

        return key.Length == 32;
    }

    private byte[] Key() =>
        TryParseKey(options.EncryptionKey, out var master)
            ? HKDF.DeriveKey(HashAlgorithmName.SHA256, master, 32, info: Info)
            : throw new DependencyUnavailableException();
}

// NV-27: 10 códigos de recuperación de un solo uso (8 caracteres sin
// letras ambiguas), guardados como PBKDF2-SHA256 con sal.
public static class RecoveryCodes
{
    public const int Count = 10;

    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private const int Iterations = 100_000;

    public static IReadOnlyList<string> Generate()
    {
        var codes = new string[Count];
        for (var index = 0; index < Count; index++)
        {
            var chars = new char[8];
            for (var position = 0; position < chars.Length; position++)
            {
                chars[position] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            }

            codes[index] = new string(chars, 0, 4) + "-" + new string(chars, 4, 4);
        }

        return codes;
    }

    public static string Normalize(string? code) =>
        (code ?? string.Empty).Replace("-", string.Empty, StringComparison.Ordinal).Trim().ToUpperInvariant();

    public static string Hash(string code)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(Normalize(code), salt, Iterations, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }

    public static bool Matches(string code, string stored)
    {
        var parts = stored.Split(':');
        if (parts.Length != 2)
        {
            return false;
        }

        var salt = Convert.FromBase64String(parts[0]);
        var expected = Convert.FromBase64String(parts[1]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(Normalize(code), salt, Iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}

// NV-27: cadena de la bitácora. `hash` = SHA-256 del formato canónico de
// los campos y del hash anterior; alterar, borrar o insertar un evento
// rompe la verificación.
public static class AuditChain
{
    public const string GenesisAction = "audit.chain.started";

    public static readonly string GenesisPrevHash = new('0', 64);

    public static string Hash(long sequence, DateTimeOffset createdAt, string actorId, string action, string targetType, string targetId, string? reason, string prevHash)
    {
        var canonical = string.Join(
            '\n',
            sequence.ToString(CultureInfo.InvariantCulture),
            createdAt.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture),
            Escape(actorId),
            Escape(action),
            Escape(targetType),
            Escape(targetId),
            reason is null ? "∅" : Escape(reason),
            prevHash);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }

    // Recalcula la cadena; devuelve el primer `sequence` roto o null.
    public static long? FirstBroken(IReadOnlyList<Domain.Entities.AuditEvent> chained)
    {
        var previous = GenesisPrevHash;
        long expectedSequence = chained.Count > 0 ? 1 : 0;
        foreach (var item in chained)
        {
            if (item.Sequence != expectedSequence || item.PrevHash != previous ||
                item.Hash != Hash(item.Sequence!.Value, item.CreatedAt, item.ActorId, item.Action, item.TargetType, item.TargetId, item.Reason, previous))
            {
                return item.Sequence ?? expectedSequence;
            }

            previous = item.Hash!;
            expectedSequence++;
        }

        return null;
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
}
