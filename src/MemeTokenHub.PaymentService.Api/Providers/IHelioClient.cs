using MemeTokenHub.PaymentService.Api.Contracts;

namespace MemeTokenHub.PaymentService.Api.Providers;

public interface IHelioClient
{
    Task<HelioCheckout> CreateCheckoutAsync(
        string paymentId,
        Offer offer,
        CreateCheckoutRequest request,
        CancellationToken cancellationToken);
}
