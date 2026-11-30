using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TheHouse.Application.Abstractions.Security;
using TheHouse.Application.Common;
using TheHouse.Domain.Entities;
using TheHouse.Infrastructure.Configuration;

namespace TheHouse.Infrastructure.Security;

public sealed class JwtTokenService(
    JwtOptions options,
    TimeProvider timeProvider) : IJwtTokenService
{
    private readonly SymmetricSecurityKey signingKey = Key(
        options.SigningKey ??
        throw new InvalidOperationException(
            "JWT signing key is not configured."));

    // NV-27 R04: la llave anterior solo valida tokens ya emitidos.
    private readonly SymmetricSecurityKey? previousKey =
        string.IsNullOrWhiteSpace(options.PreviousSigningKey) ? null : Key(options.PreviousSigningKey);

    // `kid` = huella de la llave (no revela la llave).
    private static SymmetricSecurityKey Key(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        return new SymmetricSecurityKey(bytes)
        {
            KeyId = "k" + Convert.ToHexString(SHA256.HashData(bytes))[..16].ToLowerInvariant(),
        };
    }

    public AccessToken CreateAccessToken(User user, string sessionId) =>
        CreateAccessToken(user, sessionId, mfa: false);

    public AccessToken CreateAccessToken(User user, string sessionId, bool mfa)
    {
        if (!SessionTokens.IsCanonicalSessionId(sessionId))
        {
            throw new ArgumentException(
                "Invalid session identifier.",
                nameof(sessionId));
        }

        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddSeconds(options.ExpirationSeconds);

        var jti = Convert
            .ToHexString(RandomNumberGenerator.GetBytes(16))
            .ToLowerInvariant();

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, jti),
            // NV-10: identificador de sesión (aditivo; no es obligatorio
            // al validar para aceptar tokens emitidos antes de NV-10).
            new Claim(SessionTokens.SessionIdClaim, sessionId),
            // NV-27: método de autenticación (RFC 8176): `pwd` y, con
            // segundo factor, `mfa`.
            new Claim(JwtRegisteredClaimNames.Amr, "pwd"),
            new Claim(
                JwtRegisteredClaimNames.Iat,
                now.ToUnixTimeSeconds().ToString(
                    CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer64),
        };

        Claim[] allClaims = mfa ? [.. claims, new Claim(JwtRegisteredClaimNames.Amr, "mfa")] : claims;


        var credentials = new SigningCredentials(
            signingKey,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: allClaims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return new AccessToken(
            new JwtSecurityTokenHandler().WriteToken(token),
            "Bearer",
            options.ExpirationSeconds,
            expiresAt,
            jti);
    }

    public ClaimsPrincipal ValidateAccessToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new SecurityTokenException("Invalid access token.");
        }

        var parameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = previousKey is null ? [signingKey] : [signingKey, previousKey],

            ValidateIssuer = true,
            ValidIssuer = options.Issuer,

            ValidateAudience = true,
            ValidAudience = options.Audience,

            ValidateLifetime = true,
            ClockSkew =
                TimeSpan.FromSeconds(options.ClockSkewSeconds),

            RequireExpirationTime = true,
            RequireSignedTokens = true,

            ValidAlgorithms =
                [SecurityAlgorithms.HmacSha256]
        };

        var handler = new JwtSecurityTokenHandler
        {
            MapInboundClaims = false
        };

        var principal = handler.ValidateToken(
            token,
            parameters,
            out var validatedToken);

        if (validatedToken is not JwtSecurityToken jwt ||
            !string.Equals(
                jwt.Header.Alg,
                SecurityAlgorithms.HmacSha256,
                StringComparison.Ordinal))
        {
            throw new SecurityTokenException(
                "Invalid access token.");
        }

        var requiredClaims = new[]
        {
            JwtRegisteredClaimNames.Sub,
            JwtRegisteredClaimNames.Email,
            JwtRegisteredClaimNames.Jti,
            JwtRegisteredClaimNames.Iat
        };

        if (requiredClaims.Any(required =>
                !jwt.Claims.Any(claim =>
                    claim.Type == required &&
                    !string.IsNullOrWhiteSpace(claim.Value))) ||
            !jwt.Payload.NotBefore.HasValue ||
            !jwt.Payload.Expiration.HasValue)
        {
            throw new SecurityTokenException(
                "Invalid access token.");
        }

        return principal;
    }
}
