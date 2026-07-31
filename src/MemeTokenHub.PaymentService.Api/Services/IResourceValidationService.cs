using MemeTokenHub.PaymentService.Api.Contracts;

namespace MemeTokenHub.PaymentService.Api.Services;

public interface IResourceValidationService
{
    Task ValidateAsync(CreateCheckoutRequest request, CancellationToken cancellationToken);
}
