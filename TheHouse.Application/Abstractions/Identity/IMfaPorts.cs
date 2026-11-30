using TheHouse.Domain.Entities;

namespace TheHouse.Application.Abstractions.Identity;

// NV-27: `user_mfa` (módulo Identity).
public interface IUserMfaRepository
{
    Task<UserMfa?> GetAsync(string userId, CancellationToken cancellationToken);

    Task SaveAsync(UserMfa mfa, CancellationToken cancellationToken);

    Task DeleteAsync(string userId, CancellationToken cancellationToken);
}

// NV-27: `mfaToken` del login en dos pasos (Redis): solo el hash, TTL de
// 5 minutos, un solo uso y máximo de intentos.
public interface IMfaChallengeStore
{
    Task CreateAsync(string tokenHash, string userId, TimeSpan ttl, CancellationToken cancellationToken);

    // Usuario del reto si existe y no superó los intentos; cuenta el intento.
    Task<string?> AttemptAsync(string tokenHash, int maximumAttempts, CancellationToken cancellationToken);

    Task DeleteAsync(string tokenHash, CancellationToken cancellationToken);
}

// NV-27: la sesión de la petición actual se abrió con segundo factor
// (`amr=mfa`). Lo implementa el host con el usuario de la petición.
public interface ISessionAssurance
{
    bool IsMultiFactor { get; }
}
