using System.Text.Json.Serialization;

namespace TheHouse.Application.Contracts.Auth;

// NV-27 §6: contratos del MFA con TOTP.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class MfaSetupRequest
{
    public string? Password { get; init; }
}

public sealed record MfaSetupResponse(string Secret, string OtpauthUri, int Digits, int Period, string Algorithm);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class MfaConfirmRequest
{
    public string? Code { get; init; }
}

public sealed record MfaConfirmResponse(bool Enabled, DateTimeOffset EnabledAt, IReadOnlyList<string> RecoveryCodes);

public sealed record MfaStatusResponse(bool Enabled, DateTimeOffset? EnabledAt, int RecoveryCodesLeft, bool Required);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class MfaDisableRequest
{
    public string? Password { get; init; }

    public string? Code { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class MfaVerifyRequest
{
    public string? MfaToken { get; init; }

    public string? Code { get; init; }

    public string? RecoveryCode { get; init; }
}

// 202 del login cuando la cuenta tiene MFA activo.
public sealed record MfaChallengeResponse(bool MfaRequired, string MfaToken, int ExpiresIn);

// NV-27: resultado de verificar la cadena de la bitácora.
public sealed record AuditVerifyResponse(bool Verified, long Events, long? FirstSequence, long? LastSequence, long? BrokenAtSequence);
