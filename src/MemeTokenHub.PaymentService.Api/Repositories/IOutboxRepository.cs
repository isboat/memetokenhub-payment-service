using MemeTokenHub.PaymentService.Api.Domain;

namespace MemeTokenHub.PaymentService.Api.Repositories;

public interface IOutboxRepository
{
    Task<IReadOnlyCollection<OutboxMessage>> GetPendingAsync(int limit, CancellationToken cancellationToken);
    Task MarkPublishedAsync(Guid eventId, DateTimeOffset publishedAt, CancellationToken cancellationToken);
}
