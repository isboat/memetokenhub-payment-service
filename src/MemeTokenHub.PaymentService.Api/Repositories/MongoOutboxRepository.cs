using MemeTokenHub.PaymentService.Api.Domain;
using MongoDB.Driver;

namespace MemeTokenHub.PaymentService.Api.Repositories;

public sealed class MongoOutboxRepository(IMongoDatabase database) : IOutboxRepository
{
    private readonly IMongoCollection<OutboxMessage> outbox = database.GetCollection<OutboxMessage>("Outbox");

    public async Task<IReadOnlyCollection<OutboxMessage>> GetPendingAsync(int limit, CancellationToken cancellationToken) =>
        await outbox.Find(message => message.PublishedAt == null)
            .SortBy(message => message.OccurredAt)
            .Limit(limit)
            .ToListAsync(cancellationToken);

    public Task MarkPublishedAsync(Guid eventId, DateTimeOffset publishedAt, CancellationToken cancellationToken) =>
        outbox.UpdateOneAsync(
            message => message.EventId == eventId,
            Builders<OutboxMessage>.Update.Set(message => message.PublishedAt, publishedAt),
            cancellationToken: cancellationToken);
}
