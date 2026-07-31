using MemeTokenHub.PaymentService.Api.Domain;

namespace MemeTokenHub.PaymentService.Api.Repositories;

public interface IPaymentRepository
{
    Task<Payment?> FindByCheckoutIdAsync(string checkoutId, CancellationToken cancellationToken);
    Task<Payment?> FindByIdempotencyKeyAsync(string userId, string idempotencyKey, CancellationToken cancellationToken);
    Task AddAsync(Payment payment, string idempotencyKey, CancellationToken cancellationToken);
    Task<(IReadOnlyCollection<Payment> Items, long Total)> GetHistoryAsync(string userId, int limit, int offset, CancellationToken cancellationToken);
    Task ConfirmAsync(Payment payment, Entitlement? entitlement, OutboxMessage outboxMessage, string providerEventId, CancellationToken cancellationToken);
}
