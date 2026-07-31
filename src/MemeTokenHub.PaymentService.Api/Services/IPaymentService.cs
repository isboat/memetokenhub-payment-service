using MemeTokenHub.PaymentService.Api.Contracts;

namespace MemeTokenHub.PaymentService.Api.Services;

public interface IPaymentService
{
    /// <summary>Creates a validated, server-priced checkout for the authenticated user.</summary>
    Task<CheckoutResponse> CreateCheckoutAsync(
        string userId,
        CreateCheckoutRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken);

    /// <summary>Validates and applies a signed Helio payment confirmation.</summary>
    Task ConfirmPaymentAsync(
        HelioWebhookRequest request,
        string signature,
        string rawPayload,
        string correlationId,
        CancellationToken cancellationToken);

    /// <summary>Returns a page of payment history owned by a user.</summary>
    Task<PagedResponse<PaymentResponse>> GetHistoryAsync(
        string userId,
        int limit,
        int offset,
        CancellationToken cancellationToken);

    /// <summary>Returns the user's active and expired paid entitlements.</summary>
    Task<IReadOnlyCollection<EntitlementResponse>> GetEntitlementsAsync(
        string userId,
        string? creatorId,
        string? postId,
        CancellationToken cancellationToken);

    /// <summary>Evaluates whether a user may access a creator or premium-post product.</summary>
    Task<EntitlementDecisionResponse> DecideEntitlementAsync(
        string userId,
        string creatorId,
        string? postId,
        CancellationToken cancellationToken);
}
