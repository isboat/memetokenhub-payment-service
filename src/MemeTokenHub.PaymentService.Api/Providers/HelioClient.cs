using System.Net.Http.Json;
using MemeTokenHub.PaymentService.Api.Contracts;

namespace MemeTokenHub.PaymentService.Api.Providers;

public sealed class HelioClient(HttpClient httpClient) : IHelioClient
{
    public async Task<HelioCheckout> CreateCheckoutAsync(
        string paymentId,
        Offer offer,
        CreateCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        HelioCheckoutRequest providerRequest = new(
            paymentId,
            offer.Amount,
            offer.Currency,
            request.Purpose.ToString(),
            request.TokenId,
            request.CreatorId,
            request.PostId);
        using HttpResponseMessage response = await httpClient.PostAsJsonAsync("v1/checkouts", providerRequest, cancellationToken);
        response.EnsureSuccessStatusCode();
        HelioCheckoutResponse? checkout = await response.Content.ReadFromJsonAsync<HelioCheckoutResponse>(cancellationToken);
        return checkout is null
            ? throw new InvalidOperationException("Helio returned an empty checkout response.")
            : new HelioCheckout(checkout.CheckoutId, checkout.CheckoutUrl);
    }

    private sealed record HelioCheckoutRequest(
        string Reference,
        decimal Amount,
        string Currency,
        string Purpose,
        string? TokenId,
        string? CreatorId,
        string? PostId);

    private sealed record HelioCheckoutResponse(string CheckoutId, Uri CheckoutUrl);
}
