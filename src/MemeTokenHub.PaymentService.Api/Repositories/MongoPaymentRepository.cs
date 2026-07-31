using MemeTokenHub.PaymentService.Api.Domain;
using MongoDB.Driver;

namespace MemeTokenHub.PaymentService.Api.Repositories;

public sealed class MongoPaymentRepository(IMongoDatabase database) : IPaymentRepository, IEntitlementRepository
{
    private readonly IMongoCollection<Payment> payments = database.GetCollection<Payment>("Payments");
    private readonly IMongoCollection<Entitlement> entitlements = database.GetCollection<Entitlement>("Entitlements");
    private readonly IMongoCollection<OutboxMessage> outbox = database.GetCollection<OutboxMessage>("Outbox");
    private readonly IMongoCollection<IdempotencyRecord> idempotency = database.GetCollection<IdempotencyRecord>("PaymentIdempotency");
    private readonly IMongoCollection<ProviderEvent> providerEvents = database.GetCollection<ProviderEvent>("ProviderEvents");

    public async Task<Payment?> FindByCheckoutIdAsync(string checkoutId, CancellationToken cancellationToken) =>
        await payments.Find(payment => payment.CheckoutId == checkoutId).FirstOrDefaultAsync(cancellationToken);

    public async Task<Payment?> FindByIdempotencyKeyAsync(string userId, string idempotencyKey, CancellationToken cancellationToken)
    {
        IdempotencyRecord? record = await idempotency
            .Find(item => item.UserId == userId && item.Key == idempotencyKey)
            .FirstOrDefaultAsync(cancellationToken);
        return record is null
            ? null
            : await payments.Find(payment => payment.PaymentId == record.PaymentId).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(Payment payment, string idempotencyKey, CancellationToken cancellationToken)
    {
        using IClientSessionHandle session = await database.Client.StartSessionAsync(cancellationToken: cancellationToken);
        session.StartTransaction();
        try
        {
            await payments.InsertOneAsync(session, payment, cancellationToken: cancellationToken);
            await idempotency.InsertOneAsync(
                session,
                new IdempotencyRecord { UserId = payment.UserId, Key = idempotencyKey, PaymentId = payment.PaymentId },
                cancellationToken: cancellationToken);
            await session.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await session.AbortTransactionAsync(cancellationToken);
            throw;
        }
    }

    public async Task<(IReadOnlyCollection<Payment> Items, long Total)> GetHistoryAsync(
        string userId,
        int limit,
        int offset,
        CancellationToken cancellationToken)
    {
        FilterDefinition<Payment> filter = Builders<Payment>.Filter.Eq(payment => payment.UserId, userId);
        long total = await payments.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        List<Payment> items = await payments.Find(filter)
            .SortByDescending(payment => payment.CreatedAt)
            .Skip(offset)
            .Limit(limit)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task ConfirmAsync(
        Payment payment,
        Entitlement? entitlement,
        OutboxMessage outboxMessage,
        string providerEventId,
        CancellationToken cancellationToken)
    {
        using IClientSessionHandle session = await database.Client.StartSessionAsync(cancellationToken: cancellationToken);
        session.StartTransaction();
        try
        {
            await providerEvents.InsertOneAsync(session, new ProviderEvent { EventId = providerEventId }, cancellationToken: cancellationToken);
            await payments.ReplaceOneAsync(session, item => item.PaymentId == payment.PaymentId, payment, cancellationToken: cancellationToken);
            if (entitlement is not null)
            {
                await entitlements.InsertOneAsync(session, entitlement, cancellationToken: cancellationToken);
            }

            await outbox.InsertOneAsync(session, outboxMessage, cancellationToken: cancellationToken);
            await session.CommitTransactionAsync(cancellationToken);
        }
        catch (MongoWriteException exception) when (exception.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            await session.AbortTransactionAsync(cancellationToken);
        }
        catch
        {
            await session.AbortTransactionAsync(cancellationToken);
            throw;
        }
    }

    public async Task<IReadOnlyCollection<Entitlement>> GetAsync(
        string userId,
        string? creatorId,
        string? postId,
        CancellationToken cancellationToken)
    {
        FilterDefinition<Entitlement> filter = Builders<Entitlement>.Filter.Eq(item => item.UserId, userId);
        if (!string.IsNullOrWhiteSpace(creatorId))
        {
            filter &= Builders<Entitlement>.Filter.Eq(item => item.CreatorId, creatorId);
        }

        if (!string.IsNullOrWhiteSpace(postId))
        {
            filter &= Builders<Entitlement>.Filter.Eq(item => item.PostId, postId);
        }

        return await entitlements.Find(filter).ToListAsync(cancellationToken);
    }

    private sealed class IdempotencyRecord
    {
        public required string UserId { get; init; }
        public required string Key { get; init; }
        public required string PaymentId { get; init; }
    }

    private sealed class ProviderEvent
    {
        public required string EventId { get; init; }
    }
}
