namespace TheHouse.Domain.Entities;

// NV-27: segundo factor TOTP (RFC 6238) de un usuario (módulo Identity).
// El secreto se guarda cifrado; los códigos de recuperación, como hash.
public sealed record UserMfa
{
    public string UserId { get; init; } = string.Empty;

    public byte[] SecretCipher { get; init; } = [];

    public byte[] SecretNonce { get; init; } = [];

    public int KeyVersion { get; init; } = 1;

    public MfaStatus Status { get; init; } = MfaStatus.Pending;

    public DateTimeOffset? PendingExpiresAt { get; init; }

    // Último periodo de 30 s aceptado: un código no se acepta dos veces.
    public long LastUsedStep { get; init; }

    public IReadOnlyList<string> RecoveryCodeHashes { get; init; } = [];

    public int FailedAttempts { get; init; }

    public DateTimeOffset? FailedWindowStartedAt { get; init; }

    public DateTimeOffset? LockedUntil { get; init; }

    public DateTimeOffset? EnabledAt { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }

    public bool IsEnabled => Status == MfaStatus.Enabled;
}

public enum MfaStatus
{
    Pending,
    Enabled,
}
