using StackExchange.Redis;
using TheHouse.Application.Abstractions.Identity;
using TheHouse.Application.Common;

namespace TheHouse.Infrastructure.Security;

// NV-27: retos del login en dos pasos. Solo se guarda el hash del
// `mfaToken`, con el usuario y los intentos, y TTL de 5 minutos. Cada
// intento suma 1 de forma atómica (script Lua); al pasar el máximo se borra.
// Fallo cerrado: sin Redis no hay segundo paso (503).
public sealed class RedisMfaChallengeStore(ConfigurationOptions? configuration) : IMfaChallengeStore, IDisposable
{
    private const string AttemptScript =
        "local user = redis.call('hget', KEYS[1], 'u') " +
        "if not user then return false end " +
        "local attempts = redis.call('hincrby', KEYS[1], 'a', 1) " +
        "if attempts > tonumber(ARGV[1]) then redis.call('del', KEYS[1]) return false end " +
        "return user";

    private readonly Lazy<Task<ConnectionMultiplexer>> connection =
        new(() =>
            configuration is null
                ? Task.FromException<ConnectionMultiplexer>(new DependencyUnavailableException())
                : ConnectionMultiplexer.ConnectAsync(configuration));

    public async Task CreateAsync(string tokenHash, string userId, TimeSpan ttl, CancellationToken cancellationToken)
    {
        var database = await DatabaseAsync(cancellationToken);
        await RunAsync(async () =>
        {
            var key = Key(tokenHash);
            await database.HashSetAsync(key, [new HashEntry("u", userId), new HashEntry("a", 0)]).WaitAsync(Timeout, cancellationToken);
            await database.KeyExpireAsync(key, ttl).WaitAsync(Timeout, cancellationToken);
            return 0;
        });
    }

    public async Task<string?> AttemptAsync(string tokenHash, int maximumAttempts, CancellationToken cancellationToken)
    {
        var database = await DatabaseAsync(cancellationToken);
        return await RunAsync(async () =>
        {
            var result = await database.ScriptEvaluateAsync(AttemptScript, [Key(tokenHash)], [maximumAttempts]).WaitAsync(Timeout, cancellationToken);
            return result.IsNull ? null : (string?)result;
        });
    }

    public async Task DeleteAsync(string tokenHash, CancellationToken cancellationToken)
    {
        var database = await DatabaseAsync(cancellationToken);
        await RunAsync(() => database.KeyDeleteAsync(Key(tokenHash)).WaitAsync(Timeout, cancellationToken));
    }

    private static RedisKey Key(string tokenHash) => new("thehouse:u2:mfa:challenge:v1:" + tokenHash);

    private TimeSpan Timeout => TimeSpan.FromMilliseconds(configuration?.AsyncTimeout ?? 5000);

    private static async Task<T> RunAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException)
        {
            throw new DependencyUnavailableException();
        }
    }

    private async Task<IDatabase> DatabaseAsync(CancellationToken cancellationToken)
    {
        if (configuration is null)
        {
            throw new DependencyUnavailableException();
        }

        try
        {
            var client = await connection.Value.WaitAsync(Timeout, cancellationToken);
            return client.GetDatabase();
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException)
        {
            throw new DependencyUnavailableException();
        }
    }

    public void Dispose()
    {
        if (connection.IsValueCreated && connection.Value.IsCompletedSuccessfully)
        {
            connection.Value.Result.Dispose();
        }
    }
}
