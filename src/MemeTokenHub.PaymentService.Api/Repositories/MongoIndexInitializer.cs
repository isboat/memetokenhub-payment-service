using MemeTokenHub.PaymentService.Api.Domain;
using MongoDB.Driver;

namespace MemeTokenHub.PaymentService.Api.Repositories;

public sealed class MongoIndexInitializer(
    IMongoDatabase database,
    IHostEnvironment environment,
    ILogger<MongoIndexInitializer> logger) : IHostedService
{
    private static readonly Action<ILogger, Exception?> LogIndexesReady = LoggerMessage.Define(
        LogLevel.Information,
        new EventId(1, nameof(LogIndexesReady)),
        "MongoDB payment indexes are ready");

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (environment.IsEnvironment("Testing"))
        {
            return;
        }

        await CreatePaymentIndexesAsync(cancellationToken);
        await CreateEntitlementIndexesAsync(cancellationToken);
        await CreateUniqueIndexAsync<IdempotencyIndexDocument>("PaymentIdempotency", "userId_key", ["UserId", "Key"], cancellationToken);
        await CreateUniqueIndexAsync<ProviderEventIndexDocument>("ProviderEvents", "eventId", ["EventId"], cancellationToken);
        await CreateUniqueIndexAsync<OutboxMessage>("Outbox", "eventId", ["EventId"], cancellationToken);
        LogIndexesReady(logger, null);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task CreatePaymentIndexesAsync(CancellationToken cancellationToken)
    {
        IMongoCollection<Payment> collection = database.GetCollection<Payment>("Payments");
        IEnumerable<CreateIndexModel<Payment>> indexes =
        [
            new(Builders<Payment>.IndexKeys.Ascending(payment => payment.PaymentId), new CreateIndexOptions { Unique = true, Name = "paymentId" }),
            new(Builders<Payment>.IndexKeys.Ascending(payment => payment.CheckoutId), new CreateIndexOptions { Unique = true, Name = "checkoutId" }),
            new(Builders<Payment>.IndexKeys.Ascending(payment => payment.UserId).Descending(payment => payment.CreatedAt), new CreateIndexOptions { Name = "userId_createdAt" }),
            new(Builders<Payment>.IndexKeys.Ascending(payment => payment.TokenId).Ascending(payment => payment.Status), new CreateIndexOptions { Name = "tokenId_status" })
        ];
        await collection.Indexes.CreateManyAsync(indexes, cancellationToken);
    }

    private async Task CreateEntitlementIndexesAsync(CancellationToken cancellationToken)
    {
        IMongoCollection<Entitlement> collection = database.GetCollection<Entitlement>("Entitlements");
        IEnumerable<CreateIndexModel<Entitlement>> indexes =
        [
            new(Builders<Entitlement>.IndexKeys.Ascending(item => item.EntitlementId), new CreateIndexOptions { Unique = true, Name = "entitlementId" }),
            new(Builders<Entitlement>.IndexKeys.Ascending(item => item.UserId).Ascending(item => item.CreatorId).Ascending(item => item.PostId), new CreateIndexOptions { Name = "entitlement_decision" })
        ];
        await collection.Indexes.CreateManyAsync(indexes, cancellationToken);
    }

    private async Task CreateUniqueIndexAsync<T>(
        string collectionName,
        string indexName,
        IReadOnlyCollection<string> fields,
        CancellationToken cancellationToken)
    {
        IMongoCollection<T> collection = database.GetCollection<T>(collectionName);
        IndexKeysDefinition<T> keys = fields.Skip(1).Aggregate(
            Builders<T>.IndexKeys.Ascending(fields.First()),
            (current, field) => current.Ascending(field));
        await collection.Indexes.CreateOneAsync(
            new CreateIndexModel<T>(keys, new CreateIndexOptions { Unique = true, Name = indexName }),
            cancellationToken: cancellationToken);
    }

    private sealed class IdempotencyIndexDocument
    {
        public string? UserId { get; init; }
        public string? Key { get; init; }
    }

    private sealed class ProviderEventIndexDocument
    {
        public string? EventId { get; init; }
    }
}
