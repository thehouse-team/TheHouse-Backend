using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using TheHouse.Application.Abstractions.Identity;
using TheHouse.Application.Abstractions.Security;
using TheHouse.Application.Common;
using TheHouse.Application.Contracts.Auth;
using TheHouse.Application.UseCases;
using TheHouse.Domain.Exceptions;

namespace TheHouse.Http;

// NV-27 §6: inscripción del MFA (usuario autenticado) y segundo paso del
// login (público, con `mfaToken`). Todo con `no-store`; los códigos,
// secretos y tokens nunca se registran.
public static class MfaEndpoint
{
    public const string BasePath = ApiConventions.Prefix + "/users/me/mfa";

    public const string SetupPath = BasePath + "/setup";

    public const string ConfirmPath = BasePath + "/confirm";

    public const string VerifyPath = ApiConventions.Prefix + "/auth/mfa/verify";

    private const int UserPerMinute = 5;

    private const int VerifyIpPerMinute = 10;

    public static void MapMfa(this WebApplication app)
    {
        Private(app.MapPost(SetupPath, SetupAsync), "SetupMfa", "Start the TOTP setup (password required)").Produces<MfaSetupResponse>(200);
        Private(app.MapPost(ConfirmPath, ConfirmAsync), "ConfirmMfa", "Enable MFA with the first code; returns the recovery codes once").Produces<MfaConfirmResponse>(200);
        Private(app.MapGet(BasePath, StatusAsync), "GetMfa", "MFA status").Produces<MfaStatusResponse>(200);
        Private(app.MapDelete(BasePath, DisableAsync), "DisableMfa", "Disable MFA (password and code; not for staff)").Produces(204);
        app.MapPost(VerifyPath, VerifyAsync)
            .WithName("VerifyMfaLogin").WithTags("Authentication").WithSummary("Second login step with a TOTP or recovery code")
            .Accepts<MfaVerifyRequest>("application/json")
            .Produces<LoginResponse>(200)
            .ProducesValidationProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(429).ProducesProblem(503).ProducesProblem(500)
            .AllowAnonymous()
            .DisableRateLimiting();
    }

    private static RouteHandlerBuilder Private(RouteHandlerBuilder builder, string name, string summary) =>
        builder.WithName(name).WithTags("Authentication").WithSummary(summary)
            .ProducesValidationProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(409).ProducesProblem(429).ProducesProblem(503).ProducesProblem(500)
            .AllowAnonymous().RequireTokenNotRevoked().DisableRateLimiting();

    private static Task<IResult> SetupAsync(HttpContext context, MfaService mfa, IRateLimitStore store, ILogger<MfaService> logger) =>
        UserEndpointSupport.RunAsync(context, async userId =>
        {
            await Limit(context, store, userId);
            var request = await UserEndpointSupport.ReadJsonAsync<MfaSetupRequest>(context, optional: false);
            return await Mapped(context, logger, async () => Results.Json(await mfa.SetupAsync(userId, request!, context.RequestAborted)));
        });

    private static Task<IResult> ConfirmAsync(HttpContext context, MfaService mfa, IRateLimitStore store, ILogger<MfaService> logger) =>
        UserEndpointSupport.RunAsync(context, async userId =>
        {
            await Limit(context, store, userId);
            var request = await UserEndpointSupport.ReadJsonAsync<MfaConfirmRequest>(context, optional: false);
            return await Mapped(context, logger, async () => Results.Json(await mfa.ConfirmAsync(userId, request!, context.RequestAborted)));
        });

    private static Task<IResult> StatusAsync(HttpContext context, MfaService mfa, IRateLimitStore store, UserRateLimitOptions limits) =>
        UserEndpointSupport.RunAsync(context, async userId =>
        {
            await UserEndpointSupport.EnforceAsync(context, store, RateLimitKeys.AccountUser(userId), limits.AccountPerWindow, limits.Window, limits.RetryAfterSeconds);
            return Results.Json(await mfa.StatusAsync(userId, context.RequestAborted));
        });

    private static Task<IResult> DisableAsync(HttpContext context, MfaService mfa, IRateLimitStore store, ILogger<MfaService> logger) =>
        UserEndpointSupport.RunAsync(context, async userId =>
        {
            await Limit(context, store, userId);
            var request = await UserEndpointSupport.ReadJsonAsync<MfaDisableRequest>(context, optional: false);
            return await Mapped(context, logger, async () =>
            {
                await mfa.DisableAsync(userId, request!, context.RequestAborted);
                return Results.NoContent();
            });
        });

    // Segundo paso del login: público, limitado por IP y por intentos del reto.
    private static async Task<IResult> VerifyAsync(HttpContext context, MfaService mfa, IRateLimitStore store, ILogger<MfaService> logger)
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers.Pragma = "no-cache";
        try
        {
            var address = context.Connection.RemoteIpAddress;
            if (address?.IsIPv4MappedToIPv6 == true)
            {
                address = address.MapToIPv4();
            }

            await UserEndpointSupport.EnforceAsync(context, store, RateLimitKeys.MfaVerifyIp(address?.ToString() ?? "unknown"), VerifyIpPerMinute, TimeSpan.FromMinutes(1), 60);
            var request = await UserEndpointSupport.ReadJsonAsync<MfaVerifyRequest>(context, optional: false);
            return await Mapped(context, logger, async () => Results.Json(await mfa.VerifyLoginAsync(request!, context.RequestAborted)));
        }
        catch (Exception exception) when (exception is RequestValidationException or System.Text.Json.JsonException)
        {
            return UserEndpointSupport.Error(context, 400);
        }
        catch (UserEndpointSupport.UnsupportedBodyException exception)
        {
            return UserEndpointSupport.Error(context, exception.Status);
        }
        catch (ForbiddenException exception)
        {
            return UserEndpointSupport.Error(context, 403, exception.Reason);
        }
        catch (RateLimitExceededException exception)
        {
            context.Response.Headers.RetryAfter = exception.RetryAfterSeconds.ToString(CultureInfo.InvariantCulture);
            return UserEndpointSupport.Error(context, 429, exception.Code);
        }
        catch (DependencyUnavailableException)
        {
            return UserEndpointSupport.Error(context, 503);
        }
    }

    private static Task Limit(HttpContext context, IRateLimitStore store, string userId) =>
        UserEndpointSupport.EnforceAsync(context, store, RateLimitKeys.MfaUser(userId), UserPerMinute, TimeSpan.FromMinutes(1), 60);

    // Traduce los errores del MFA a su status y código, y deja una señal sin
    // datos personales para el monitoreo (NV-27 R06).
    private static async Task<IResult> Mapped(HttpContext context, ILogger logger, Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (MfaException exception)
        {
            if (exception.Code == MfaRules.CodeInvalid)
            {
                logger.LogWarning("NV-27: código de MFA rechazado.");
            }

            return UserEndpointSupport.Error(context, exception.Status, exception.Code);
        }
        catch (RateLimitExceededException exception) when (exception.Code == MfaRules.Locked)
        {
            logger.LogWarning("NV-27: verificación de MFA bloqueada por intentos.");
            throw;
        }
    }
}

// NV-27: la sesión de la petición tiene `amr=mfa` en su access token.
public sealed class HttpSessionAssurance(IHttpContextAccessor accessor) : ISessionAssurance
{
    public bool IsMultiFactor =>
        accessor.HttpContext?.User.FindAll(JwtRegisteredClaimNames.Amr).Any(claim => claim.Value == "mfa") == true;
}
