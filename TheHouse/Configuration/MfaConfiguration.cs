using MongoDB.Driver;
using StackExchange.Redis;
using TheHouse.Application.Abstractions.Identity;
using TheHouse.Application.Common;
using TheHouse.Application.UseCases;
using TheHouse.Http;
using TheHouse.Infrastructure.Configuration;
using TheHouse.Infrastructure.Persistence.Mongo;
using TheHouse.Infrastructure.Security;

namespace TheHouse.Configuration;

// NV-27: MFA con TOTP, retos del login en dos pasos y la señal `amr=mfa`
// que exige el staff. Sin `Mfa:EncryptionKey` el MFA responde 503 y el
// staff sigue sin poder usar sus rutas (falla cerrado).
public static class MfaConfiguration
{
    public static void AddMfa(this WebApplicationBuilder builder)
    {
        var options = builder.Configuration.GetSection("Mfa").Get<MfaOptions>() ?? new MfaOptions();
        if (builder.Environment.IsProduction())
        {
            // En producción el MFA del staff nunca se apaga por configuración.
            options.RequireForStaff = true;
        }

        builder.Services.AddSingleton(options);
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<ISessionAssurance, HttpSessionAssurance>();
        builder.Services.AddSingleton<IUserMfaRepository>(provider =>
        {
            var database = provider.GetService<IMongoDatabase>();
            return database is null ? new UnavailableUserMfaRepository() : new MongoUserMfaRepository(database);
        });

        var redis = builder.Configuration.GetSection("Redis").Get<RedisOptions>() ?? new RedisOptions();
        ConfigurationOptions? configuration = redis.Enabled ? RedisAccess.Build(redis) : null;
        builder.Services.AddSingleton<IMfaChallengeStore>(_ => new RedisMfaChallengeStore(configuration));
        builder.Services.AddSingleton<MfaService>();
        builder.Services.AddSingleton<IAccountDeletionParticipant, MfaDeletionParticipant>();
    }
}
