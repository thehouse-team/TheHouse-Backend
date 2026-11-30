using System.Security.Cryptography;
using TheHouse.Application.Abstractions.Identity;
using TheHouse.Application.Abstractions.Persistence;
using TheHouse.Application.Abstractions.Security;
using TheHouse.Application.Common;
using TheHouse.Application.Contracts.Auth;
using TheHouse.Domain.Entities;
using TheHouse.Domain.Exceptions;

namespace TheHouse.Application.UseCases;

// NV-27: error del MFA con su status y código del contrato (§11).
public sealed class MfaException(int status, string code) : Exception(code)
{
    public int Status { get; } = status;

    public string Code { get; } = code;
}

// NV-27: la contraseña es correcta pero la cuenta tiene MFA; el login
// responde 202 con este reto en vez de tokens.
public sealed class MfaRequiredException(MfaChallengeResponse challenge) : Exception("MFA required.")
{
    public MfaChallengeResponse Challenge { get; } = challenge;
}

public static class MfaRules
{
    public static readonly TimeSpan SetupLifetime = TimeSpan.FromMinutes(10);

    public static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(5);

    public static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(15);

    public const int MaximumFailures = 5;

    public const int MaximumChallengeAttempts = 5;

    public const string AlreadyEnabled = "mfa_already_enabled";
    public const string NotEnabled = "mfa_not_enabled";
    public const string SetupExpired = "mfa_setup_expired";
    public const string CodeInvalid = "mfa_code_invalid";
    public const string TokenInvalid = "mfa_token_invalid";
    public const string Required = "mfa_required";
    public const string RequiredForStaff = "mfa_required_for_staff";
    public const string Locked = "mfa_locked";

    public static string NewChallengeToken() => Base64Url(RandomNumberGenerator.GetBytes(32));

    public static bool IsWellFormedChallengeToken(string? token) =>
        token is { Length: 43 } && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

// NV-27 R01/R02: inscripción, login en dos pasos y desactivación del MFA.
public sealed class MfaService(
    IUserMfaRepository mfaRepository,
    IMfaChallengeStore challenges,
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IStaffRoleRepository staffRoles,
    IAuditRepository audit,
    SessionService sessions,
    MfaOptions options,
    TimeProvider timeProvider)
{
    private readonly MfaSecretProtector protector = new(options);

    public async Task<MfaSetupResponse> SetupAsync(string userId, MfaSetupRequest request, CancellationToken cancellationToken)
    {
        EnsureConfigured();
        var user = await VerifyPasswordAsync(userId, request.Password, cancellationToken);
        var existing = await mfaRepository.GetAsync(userId, cancellationToken);
        if (existing is { IsEnabled: true })
        {
            throw new MfaException(409, MfaRules.AlreadyEnabled);
        }

        var now = timeProvider.GetUtcNow();
        var secret = RandomNumberGenerator.GetBytes(Totp.SecretBytes);
        var (cipher, nonce) = protector.Protect(userId, secret);
        await mfaRepository.SaveAsync(
            new UserMfa
            {
                UserId = userId,
                SecretCipher = cipher,
                SecretNonce = nonce,
                Status = MfaStatus.Pending,
                PendingExpiresAt = now.Add(MfaRules.SetupLifetime),
                UpdatedAt = now,
            },
            cancellationToken);
        var response = new MfaSetupResponse(Totp.Base32(secret), Totp.OtpauthUri(options.Issuer, user.Email, secret), Totp.Digits, Totp.PeriodSeconds, "SHA1");
        CryptographicOperations.ZeroMemory(secret);
        return response;
    }

    public async Task<MfaConfirmResponse> ConfirmAsync(string userId, MfaConfirmRequest request, CancellationToken cancellationToken)
    {
        EnsureConfigured();
        var now = timeProvider.GetUtcNow();
        var mfa = await mfaRepository.GetAsync(userId, cancellationToken);
        if (mfa is null || mfa.IsEnabled)
        {
            throw new MfaException(409, mfa is null ? MfaRules.NotEnabled : MfaRules.AlreadyEnabled);
        }

        if (mfa.PendingExpiresAt is not { } expires || expires <= now)
        {
            throw new MfaException(409, MfaRules.SetupExpired);
        }

        EnsureNotLocked(mfa, now);
        var step = Totp.Verify(Secret(mfa), request.Code, now, mfa.LastUsedStep);
        if (step is null)
        {
            await RegisterFailureAsync(mfa, now, cancellationToken);
            throw new MfaException(400, MfaRules.CodeInvalid);
        }

        var codes = RecoveryCodes.Generate();
        await mfaRepository.SaveAsync(
            mfa with
            {
                Status = MfaStatus.Enabled,
                PendingExpiresAt = null,
                LastUsedStep = step.Value,
                RecoveryCodeHashes = codes.Select(RecoveryCodes.Hash).ToArray(),
                FailedAttempts = 0,
                FailedWindowStartedAt = null,
                LockedUntil = null,
                EnabledAt = now,
                UpdatedAt = now,
            },
            cancellationToken);
        await AuditLog.AppendAsync(audit, timeProvider, userId, "mfa.enabled", "user", userId, null, cancellationToken);
        return new MfaConfirmResponse(true, now, codes);
    }

    public async Task<MfaStatusResponse> StatusAsync(string userId, CancellationToken cancellationToken)
    {
        var mfa = await mfaRepository.GetAsync(userId, cancellationToken);
        var staff = await IsStaffAsync(userId, cancellationToken);
        return mfa is { IsEnabled: true }
            ? new MfaStatusResponse(true, mfa.EnabledAt, mfa.RecoveryCodeHashes.Count, staff)
            : new MfaStatusResponse(false, null, 0, staff);
    }

    public async Task DisableAsync(string userId, MfaDisableRequest request, CancellationToken cancellationToken)
    {
        EnsureConfigured();
        if (await IsStaffAsync(userId, cancellationToken))
        {
            throw new ForbiddenException(MfaRules.RequiredForStaff);
        }

        await VerifyPasswordAsync(userId, request.Password, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var mfa = await mfaRepository.GetAsync(userId, cancellationToken);
        if (mfa is not { IsEnabled: true })
        {
            throw new MfaException(409, MfaRules.NotEnabled);
        }

        EnsureNotLocked(mfa, now);
        if (Totp.Verify(Secret(mfa), request.Code, now, mfa.LastUsedStep) is null)
        {
            await RegisterFailureAsync(mfa, now, cancellationToken);
            throw new MfaException(400, MfaRules.CodeInvalid);
        }

        await mfaRepository.DeleteAsync(userId, cancellationToken);
        await AuditLog.AppendAsync(audit, timeProvider, userId, "mfa.disabled", "user", userId, null, cancellationToken);
    }

    public async Task<bool> IsEnabledAsync(string userId, CancellationToken cancellationToken) =>
        (await mfaRepository.GetAsync(userId, cancellationToken)) is { IsEnabled: true };

    public async Task<MfaChallengeResponse> ChallengeAsync(string userId, CancellationToken cancellationToken)
    {
        var token = MfaRules.NewChallengeToken();
        await challenges.CreateAsync(SessionTokens.Hash(token), userId, MfaRules.ChallengeLifetime, cancellationToken);
        return new MfaChallengeResponse(true, token, (int)MfaRules.ChallengeLifetime.TotalSeconds);
    }

    // Segundo paso del login: código TOTP o de recuperación.
    public async Task<LoginResponse> VerifyLoginAsync(MfaVerifyRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.Code) == string.IsNullOrEmpty(request.RecoveryCode))
        {
            throw new RequestValidationException("code", "Send exactly one of code or recoveryCode.");
        }

        if (!MfaRules.IsWellFormedChallengeToken(request.MfaToken))
        {
            throw new MfaException(401, MfaRules.TokenInvalid);
        }

        EnsureConfigured();
        var tokenHash = SessionTokens.Hash(request.MfaToken!);
        var userId = await challenges.AttemptAsync(tokenHash, MfaRules.MaximumChallengeAttempts, cancellationToken)
            ?? throw new MfaException(401, MfaRules.TokenInvalid);
        var user = await users.GetByIdAsync(userId, cancellationToken) ?? throw new MfaException(401, MfaRules.TokenInvalid);
        var mfa = await mfaRepository.GetAsync(userId, cancellationToken);
        if (mfa is not { IsEnabled: true })
        {
            throw new MfaException(401, MfaRules.TokenInvalid);
        }

        var now = timeProvider.GetUtcNow();
        EnsureNotLocked(mfa, now);
        UserMfa? accepted = null;
        if (!string.IsNullOrEmpty(request.Code))
        {
            if (Totp.Verify(Secret(mfa), request.Code, now, mfa.LastUsedStep) is { } step)
            {
                accepted = mfa with { LastUsedStep = step };
            }
        }
        else
        {
            var match = mfa.RecoveryCodeHashes.FirstOrDefault(hash => RecoveryCodes.Matches(request.RecoveryCode!, hash));
            if (match is not null)
            {
                accepted = mfa with { RecoveryCodeHashes = mfa.RecoveryCodeHashes.Where(hash => hash != match).ToArray() };
            }
        }

        if (accepted is null)
        {
            await RegisterFailureAsync(mfa, now, cancellationToken);
            throw new MfaException(400, MfaRules.CodeInvalid);
        }

        await mfaRepository.SaveAsync(accepted with { FailedAttempts = 0, FailedWindowStartedAt = null, LockedUntil = null, UpdatedAt = now }, cancellationToken);
        await challenges.DeleteAsync(tokenHash, cancellationToken);
        var session = await sessions.StartAsync(user, cancellationToken, mfa: true);
        await AuditLog.AppendAsync(audit, timeProvider, userId, string.IsNullOrEmpty(request.Code) ? "mfa.login.recovery_code" : "mfa.login", "user", userId, null, cancellationToken);
        return session;
    }

    private async Task<User> VerifyPasswordAsync(string userId, string? password, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new RequestValidationException("password", "password is required.");
        }

        var user = await users.GetByIdAsync(userId, cancellationToken) ?? throw new NotFoundException("user");
        if (!passwordHasher.Verify(password, user.PasswordHash).IsValid)
        {
            throw new ForbiddenException("password_mismatch");
        }

        return user;
    }

    private async Task<bool> IsStaffAsync(string userId, CancellationToken cancellationToken) =>
        (await staffRoles.GetAsync(userId, cancellationToken))?.Roles.Count > 0;

    private byte[] Secret(UserMfa mfa) => protector.Unprotect(mfa.UserId, mfa.SecretCipher, mfa.SecretNonce);

    private void EnsureConfigured()
    {
        if (!options.IsConfigured)
        {
            throw new DependencyUnavailableException();
        }
    }

    private static void EnsureNotLocked(UserMfa mfa, DateTimeOffset now)
    {
        if (mfa.LockedUntil is { } until && until > now)
        {
            throw new RateLimitExceededException((int)Math.Ceiling((until - now).TotalSeconds), MfaRules.Locked);
        }
    }

    // 5 códigos fallidos en 15 minutos bloquean la verificación 15 minutos.
    private async Task RegisterFailureAsync(UserMfa mfa, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var fresh = mfa.FailedWindowStartedAt is not { } started || now - started > MfaRules.FailureWindow;
        var attempts = fresh ? 1 : mfa.FailedAttempts + 1;
        var locked = attempts >= MfaRules.MaximumFailures;
        await mfaRepository.SaveAsync(
            mfa with
            {
                FailedAttempts = locked ? 0 : attempts,
                FailedWindowStartedAt = locked ? null : fresh ? now : mfa.FailedWindowStartedAt,
                LockedUntil = locked ? now.Add(MfaRules.FailureWindow) : mfa.LockedUntil,
                UpdatedAt = now,
            },
            cancellationToken);
        if (locked)
        {
            await AuditLog.AppendAsync(audit, timeProvider, mfa.UserId, "mfa.locked", "user", mfa.UserId, null, cancellationToken);
        }
    }
}

// NV-27 + NV-10: al eliminar la cuenta se borra su segundo factor.
public sealed class MfaDeletionParticipant(IUserMfaRepository mfaRepository) : TheHouse.Application.Abstractions.Identity.IAccountDeletionParticipant
{
    public Task<TheHouse.Application.Abstractions.Identity.AccountDeletionCheck> CheckAsync(string userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        Task.FromResult(TheHouse.Application.Abstractions.Identity.AccountDeletionCheck.None);

    public Task EraseAsync(string userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        mfaRepository.DeleteAsync(userId, cancellationToken);
}
