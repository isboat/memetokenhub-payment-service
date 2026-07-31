using MemeTokenHub.PaymentService.Api.Domain;

namespace MemeTokenHub.PaymentService.Api.Repositories;

public interface IEntitlementRepository
{
    Task<IReadOnlyCollection<Entitlement>> GetAsync(string userId, string? creatorId, string? postId, CancellationToken cancellationToken);
}
