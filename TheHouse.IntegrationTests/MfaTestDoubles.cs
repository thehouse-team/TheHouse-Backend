using TheHouse.Application.Abstractions.Identity;
using TheHouse.Application.Common;
using TheHouse.Domain.Entities;

namespace TheHouse.IntegrationTests;

// NV-27: MFA en memoria para las pruebas (mismo contrato que MongoDB y Redis).
public sealed class InMemoryUserMfaRepository : IUserMfaRepository
{
    private readonly object gate = new();

    public Dictionary<string, UserMfa> Items { get; } = new(StringComparer.Ordinal);

    public bool Unavailable { get; set; }

    public Task<UserMfa?> GetAsync(string userId, CancellationToken cancellationToken)
    {
        Guard();
        lock (gate)
        {
            return Task.FromResult(Items.TryGetValue(userId, out var mfa) ? mfa : null);
        }
    }

    public Task SaveAsync(UserMfa mfa, CancellationToken cancellationToken)
    {
        Guard();
        lock (gate)
        {
            Items[mfa.UserId] = mfa;
        }

        return Task.CompletedTask;
    }

    public Task DeleteAsync(string userId, CancellationToken cancellationToken)
    {
        Guard();
        lock (gate)
        {
            Items.Remove(userId);
        }

        return Task.CompletedTask;
    }

    private void Guard()
    {
        if (Unavailable)
        {
            throw new DependencyUnavailableException();
        }
    }
}

public sealed class InMemoryMfaChallengeStore : IMfaChallengeStore
{
    private readonly object gate = new();

    private readonly Dictionary<string, (string UserId, int Attempts, DateTimeOffset ExpiresAt)> challenges = new(StringComparer.Ordinal);

    public int Count
    {
        get
        {
            lock (gate)
            {
                return challenges.Count;
            }
        }
    }

    public Task CreateAsync(string tokenHash, string userId, TimeSpan ttl, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            challenges[tokenHash] = (userId, 0, DateTimeOffset.UtcNow.Add(ttl));
        }

        return Task.CompletedTask;
    }

    public Task<string?> AttemptAsync(string tokenHash, int maximumAttempts, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            if (!challenges.TryGetValue(tokenHash, out var challenge) || challenge.ExpiresAt <= DateTimeOffset.UtcNow)
            {
                challenges.Remove(tokenHash);
                return Task.FromResult<string?>(null);
            }

            var attempts = challenge.Attempts + 1;
            if (attempts > maximumAttempts)
            {
                challenges.Remove(tokenHash);
                return Task.FromResult<string?>(null);
            }

            challenges[tokenHash] = challenge with { Attempts = attempts };
            return Task.FromResult<string?>(challenge.UserId);
        }
    }

    public Task DeleteAsync(string tokenHash, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            challenges.Remove(tokenHash);
        }

        return Task.CompletedTask;
    }

    // Vence todos los retos (prueba de expiración).
    public void ExpireAll()
    {
        lock (gate)
        {
            foreach (var key in challenges.Keys.ToList())
            {
                challenges[key] = challenges[key] with { ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(-1) };
            }
        }
    }
}
