using MemeTokenHub.PaymentService.Api.Contracts;
using MemeTokenHub.PaymentService.Api.Domain;

namespace MemeTokenHub.PaymentService.Api.Services;

public sealed class StaticOfferService(IConfiguration configuration) : IOfferService
{
    public Task<Offer> ResolveAsync(CreateCheckoutRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        decimal amount = request.Purpose switch
        {
            PaymentPurpose.TokenPurchase => configuration.GetValue("Offers:TokenPurchase", 10.00m),
            PaymentPurpose.CreatorSubscription => configuration.GetValue("Offers:CreatorSubscription", 5.00m),
            PaymentPurpose.Tip => configuration.GetValue("Offers:Tip", 2.00m),
            PaymentPurpose.PremiumPost => configuration.GetValue("Offers:PremiumPost", 3.00m),
            _ => throw new ArgumentOutOfRangeException(nameof(request))
        };
        decimal platformFee = decimal.Round(amount * 0.05m, 2, MidpointRounding.ToEven);
        return Task.FromResult(new Offer(amount, request.Currency.ToUpperInvariant(), platformFee, amount - platformFee));
    }
}
