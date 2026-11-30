using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using TheHouse.Application.Abstractions.Identity;
using TheHouse.Application.Common;
using TheHouse.Domain.Entities;

namespace TheHouse.Infrastructure.Persistence.Mongo;

// NV-27: `user_mfa` (módulo Identity). El secreto TOTP va cifrado
// (AES-GCM) y los códigos de recuperación como hash PBKDF2.
public sealed class UserMfaDocument
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("userId")]
    public string UserId { get; set; } = string.Empty;

    [BsonElement("secretCipher")]
    public byte[] SecretCipher { get; set; } = [];

    [BsonElement("secretNonce")]
    public byte[] SecretNonce { get; set; } = [];

    [BsonElement("keyVersion")]
    public int KeyVersion { get; set; } = 1;

    [BsonElement("status")]
    public string Status { get; set; } = "pending";

    [BsonElement("pendingExpiresAt")]
    [BsonIgnoreIfNull]
    public DateTime? PendingExpiresAt { get; set; }

    [BsonElement("lastUsedStep")]
    public long LastUsedStep { get; set; }

    [BsonElement("recoveryCodeHashes")]
    public List<string> RecoveryCodeHashes { get; set; } = [];

    [BsonElement("failedAttempts")]
    public int FailedAttempts { get; set; }

    [BsonElement("failedWindowStartedAt")]
    [BsonIgnoreIfNull]
    public DateTime? FailedWindowStartedAt { get; set; }

    [BsonElement("lockedUntil")]
    [BsonIgnoreIfNull]
    public DateTime? LockedUntil { get; set; }

    [BsonElement("enabledAt")]
    [BsonIgnoreIfNull]
    public DateTime? EnabledAt { get; set; }

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}

public sealed class MongoUserMfaRepository(IMongoDatabase database) : IUserMfaRepository, IDisposable
{
    private readonly SemaphoreSlim indexGate = new(1, 1);

    private volatile bool indexReady;

    private IMongoCollection<UserMfaDocument> Collection => database.GetCollection<UserMfaDocument>("user_mfa");

    public Task<UserMfa?> GetAsync(string userId, CancellationToken cancellationToken) =>
        MongoCalls.Run(async () =>
        {
            var document = await Collection.Find(item => item.UserId == userId).FirstOrDefaultAsync(cancellationToken);
            return document is null ? null : Map(document);
        });

    public async Task SaveAsync(UserMfa mfa, CancellationToken cancellationToken)
    {
        await EnsureIndexesAsync(cancellationToken);
        var update = Builders<UserMfaDocument>.Update
            .SetOnInsert(item => item.Id, ObjectId.GenerateNewId())
            .Set(item => item.SecretCipher, mfa.SecretCipher)
            .Set(item => item.SecretNonce, mfa.SecretNonce)
            .Set(item => item.KeyVersion, mfa.KeyVersion)
            .Set(item => item.Status, mfa.Status == MfaStatus.Enabled ? "enabled" : "pending")
            .Set(item => item.PendingExpiresAt, Utc(mfa.PendingExpiresAt))
            .Set(item => item.LastUsedStep, mfa.LastUsedStep)
            .Set(item => item.RecoveryCodeHashes, mfa.RecoveryCodeHashes.ToList())
            .Set(item => item.FailedAttempts, mfa.FailedAttempts)
            .Set(item => item.FailedWindowStartedAt, Utc(mfa.FailedWindowStartedAt))
            .Set(item => item.LockedUntil, Utc(mfa.LockedUntil))
            .Set(item => item.EnabledAt, Utc(mfa.EnabledAt))
            .Set(item => item.UpdatedAt, MongoDates.ToUtc(mfa.UpdatedAt));
        await MongoCalls.Run(() => Collection.UpdateOneAsync(item => item.UserId == mfa.UserId, update, new UpdateOptions { IsUpsert = true }, cancellationToken));
    }

    public Task DeleteAsync(string userId, CancellationToken cancellationToken) =>
        MongoCalls.Run(() => Collection.DeleteOneAsync(item => item.UserId == userId, cancellationToken));

    private static DateTime? Utc(DateTimeOffset? value) => value is { } at ? MongoDates.ToUtc(at) : null;

    private static DateTimeOffset? FromUtc(DateTime? value) => value is { } at ? MongoDates.FromUtc(at) : null;

    private static UserMfa Map(UserMfaDocument document) =>
        new()
        {
            UserId = document.UserId,
            SecretCipher = document.SecretCipher,
            SecretNonce = document.SecretNonce,
            KeyVersion = document.KeyVersion,
            Status = document.Status == "enabled" ? MfaStatus.Enabled : MfaStatus.Pending,
            PendingExpiresAt = FromUtc(document.PendingExpiresAt),
            LastUsedStep = document.LastUsedStep,
            RecoveryCodeHashes = document.RecoveryCodeHashes,
            FailedAttempts = document.FailedAttempts,
            FailedWindowStartedAt = FromUtc(document.FailedWindowStartedAt),
            LockedUntil = FromUtc(document.LockedUntil),
            EnabledAt = FromUtc(document.EnabledAt),
            UpdatedAt = MongoDates.FromUtc(document.UpdatedAt),
        };

    private async Task EnsureIndexesAsync(CancellationToken cancellationToken)
    {
        if (indexReady)
        {
            return;
        }

        await indexGate.WaitAsync(cancellationToken);
        try
        {
            if (!indexReady)
            {
                await MongoCalls.Run(() => Collection.Indexes.CreateOneAsync(
                    new CreateIndexModel<UserMfaDocument>(
                        Builders<UserMfaDocument>.IndexKeys.Ascending(item => item.UserId),
                        new CreateIndexOptions { Unique = true, Name = "ux_user_mfa_user" }),
                    cancellationToken: cancellationToken));
                indexReady = true;
            }
        }
        finally
        {
            indexGate.Release();
        }
    }

    public void Dispose() => indexGate.Dispose();
}

// Sin MongoDB, el MFA falla cerrado (503).
public sealed class UnavailableUserMfaRepository : IUserMfaRepository
{
    public Task<UserMfa?> GetAsync(string userId, CancellationToken cancellationToken) => throw new DependencyUnavailableException();

    public Task SaveAsync(UserMfa mfa, CancellationToken cancellationToken) => throw new DependencyUnavailableException();

    public Task DeleteAsync(string userId, CancellationToken cancellationToken) => throw new DependencyUnavailableException();
}
