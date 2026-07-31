using MemeTokenHub.PaymentService.Api.Contracts;

namespace MemeTokenHub.PaymentService.Api.Services;

public interface IOfferService
{
    Task<Offer> ResolveAsync(CreateCheckoutRequest request, CancellationToken cancellationToken);
}
