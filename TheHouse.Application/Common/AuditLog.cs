using TheHouse.Application.Abstractions.Persistence;
using TheHouse.Application.Contracts.Auth;
using TheHouse.Domain.Entities;

namespace TheHouse.Application.Common;

// NV-27 R05: escritura y verificación de la bitácora encadenada. Cada evento
// toma el siguiente `sequence` y el hash del anterior; el índice único de
// `sequence` evita bifurcaciones entre réplicas (si otra réplica escribió
// primero, se recalcula). El primer evento de la cadena sella los eventos
// anteriores a NV-27.
public static class AuditLog
{
    private const int Attempts = 5;

    private const int VerifyBatch = 1000;

    private const int VerifyMaximum = 200_000;

    public static async Task AppendAsync(
        IAuditRepository audit,
        TimeProvider timeProvider,
        string actorId,
        string action,
        string targetType,
        string targetId,
        string? reason,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var last = await audit.LastChainedAsync(cancellationToken);
            if (last is null)
            {
                var (count, lastId) = await audit.UnchainedAsync(cancellationToken);
                if (!await audit.TryAppendChainedAsync(Chained(1, AuditChain.GenesisPrevHash, Millis(timeProvider.GetUtcNow()), "system", AuditChain.GenesisAction, "audit_events", lastId ?? "none", $"legacy_events={count}"), cancellationToken))
                {
                    continue;
                }

                last = await audit.LastChainedAsync(cancellationToken);
                if (last is null)
                {
                    continue;
                }
            }

            var next = Chained(last.Sequence!.Value + 1, last.Hash!, Millis(timeProvider.GetUtcNow()), actorId, action, targetType, targetId, reason);
            if (await audit.TryAppendChainedAsync(next, cancellationToken))
            {
                return;
            }
        }

        throw new DependencyUnavailableException();
    }

    public static async Task<AuditVerifyResponse> VerifyAsync(IAuditRepository audit, CancellationToken cancellationToken)
    {
        var chained = new List<AuditEvent>();
        long from = 1;
        while (chained.Count < VerifyMaximum)
        {
            var batch = await audit.ListChainedAsync(from, VerifyBatch, cancellationToken);
            chained.AddRange(batch);
            if (batch.Count < VerifyBatch)
            {
                break;
            }

            from = batch[^1].Sequence!.Value + 1;
        }

        var broken = AuditChain.FirstBroken(chained);
        return new AuditVerifyResponse(broken is null, chained.Count, chained.FirstOrDefault()?.Sequence, chained.LastOrDefault()?.Sequence, broken);
    }

    private static AuditEvent Chained(long sequence, string prevHash, DateTimeOffset createdAt, string actorId, string action, string targetType, string targetId, string? reason) =>
        new(string.Empty, actorId, action, targetType, targetId, reason, createdAt, sequence, prevHash,
            AuditChain.Hash(sequence, createdAt, actorId, action, targetType, targetId, reason, prevHash));

    // MongoDB guarda milisegundos: el hash usa la misma precisión.
    private static DateTimeOffset Millis(DateTimeOffset value)
    {
        var utc = value.ToUniversalTime();
        return new DateTimeOffset(utc.Ticks - (utc.Ticks % TimeSpan.TicksPerMillisecond), TimeSpan.Zero);
    }
}
