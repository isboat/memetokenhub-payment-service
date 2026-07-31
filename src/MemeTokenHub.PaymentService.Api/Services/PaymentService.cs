using System.Text.Json;
using MemeTokenHub.PaymentService.Api.Contracts;
using MemeTokenHub.PaymentService.Api.Domain;
using MemeTokenHub.PaymentService.Api.Providers;
using MemeTokenHub.PaymentService.Api.Repositories;

namespace MemeTokenHub.PaymentService.Api.Services;

public sealed class PaymentService(
    IPaymentRepository paymentRepository,
    IEntitlementRepository entitlementRepository,
    IOfferService offerService,
    IResourceValidationService resourceValidationService,
    IHelioClient helioClient,
    IWebhookSignatureVerifier signatureVerifier,
    TimeProvider timeProvider) : IPaymentService
{
    /// <inheritdoc />
    public async Task<CheckoutResponse> CreateCheckoutAsync(
        string userId,
        CreateCheckoutRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        Payment? existingPayment = await paymentRepository.FindByIdempotencyKeyAsync(userId, idempotencyKey, cancellationToken);
        if (existingPayment is not null)
        {
            return MapExistingCheckout(existingPayment);
        }

        await resourceValidationService.ValidateAsync(request, cancellationToken);
        Offer offer = await offerService.ResolveAsync(request, cancellationToken);
        string paymentId = Guid.NewGuid().ToString("N");
        HelioCheckout checkout = await helioClient.CreateCheckoutAsync(paymentId, offer, request, cancellationToken);
        Payment payment = new()
        {
            PaymentId = paymentId,
            UserId = userId,
            TokenId = request.TokenId,
            CreatorId = request.CreatorId,
            PostId = request.PostId,
            Purpose = request.Purpose,
            Amount = offer.Amount,
            PlatformFee = offer.PlatformFee,
            CreatorAmount = offer.CreatorAmount,
            Currency = offer.Currency,
            CheckoutId = checkout.CheckoutId,
            CheckoutUrl = checkout.CheckoutUrl.AbsoluteUri,
            CreatedAt = timeProvider.GetUtcNow()
        };
        await paymentRepository.AddAsync(payment, idempotencyKey, cancellationToken);
        return new CheckoutResponse(paymentId, checkout.CheckoutId, checkout.CheckoutUrl, offer.Amount, offer.Currency);
    }

    /// <inheritdoc />
    public async Task ConfirmPaymentAsync(
        HelioWebhookRequest request,
        string signature,
        string rawPayload,
        string correlationId,
        CancellationToken cancellationToken)
    {
        if (!signatureVerifier.IsValid(rawPayload, signature))
        {
            throw new UnauthorizedAccessException("The Helio webhook signature is invalid.");
        }

        Payment payment = await paymentRepository.FindByCheckoutIdAsync(request.CheckoutId, cancellationToken)
            ?? throw new KeyNotFoundException("The checkout could not be found.");
        if (payment.Status == PaymentStatus.Completed)
        {
            return;
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        payment.Confirm(request.TransactionId, request.ReceiptUrl, now);
        Entitlement? entitlement = CreateEntitlement(payment, now);
        PaymentConfirmedEvent eventPayload = new(payment.PaymentId, payment.UserId, payment.Purpose, payment.Amount, payment.Currency);
        OutboxMessage outboxMessage = new()
        {
            EventId = Guid.NewGuid(),
            EventType = "PaymentConfirmed",
            SubjectId = payment.PaymentId,
            CorrelationId = correlationId,
            Payload = JsonSerializer.Serialize(eventPayload),
            OccurredAt = now
        };
        await paymentRepository.ConfirmAsync(payment, entitlement, outboxMessage, request.EventId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResponse<PaymentResponse>> GetHistoryAsync(
        string userId,
        int limit,
        int offset,
        CancellationToken cancellationToken)
    {
        (IReadOnlyCollection<Payment> payments, long total) = await paymentRepository.GetHistoryAsync(userId, limit, offset, cancellationToken);
        return new PagedResponse<PaymentResponse>(payments.Select(MapPayment).ToArray(), limit, offset, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<EntitlementResponse>> GetEntitlementsAsync(
        string userId,
        string? creatorId,
        string? postId,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<Entitlement> entitlements = await entitlementRepository.GetAsync(userId, creatorId, postId, cancellationToken);
        DateTimeOffset now = timeProvider.GetUtcNow();
        return entitlements.Select(item => MapEntitlement(item, now)).ToArray();
    }

    /// <inheritdoc />
    public async Task<EntitlementDecisionResponse> DecideEntitlementAsync(
        string userId,
        string creatorId,
        string? postId,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<Entitlement> entitlements = await entitlementRepository.GetAsync(userId, creatorId, postId, cancellationToken);
        DateTimeOffset now = timeProvider.GetUtcNow();
        Entitlement? active = entitlements.FirstOrDefault(item => item.IsActive(now));
        return new EntitlementDecisionResponse(active is not null, active?.ExpiresAt);
    }

    private static CheckoutResponse MapExistingCheckout(Payment payment) =>
        new(payment.PaymentId, payment.CheckoutId, new Uri(payment.CheckoutUrl), payment.Amount, payment.Currency);

    private static Entitlement? CreateEntitlement(Payment payment, DateTimeOffset now)
    {
        if (payment.Purpose is PaymentPurpose.TokenPurchase or PaymentPurpose.Tip || payment.CreatorId is null)
        {
            return null;
        }

        return new Entitlement
        {
            EntitlementId = Guid.NewGuid().ToString("N"),
            PaymentId = payment.PaymentId,
            UserId = payment.UserId,
            CreatorId = payment.CreatorId,
            PostId = payment.PostId,
            AccessType = payment.Purpose.ToString(),
            StartsAt = now,
            ExpiresAt = payment.Purpose == PaymentPurpose.CreatorSubscription ? now.AddMonths(1) : null
        };
    }

    private static PaymentResponse MapPayment(Payment payment) => new(
        payment.PaymentId,
        payment.UserId,
        payment.TokenId,
        payment.CreatorId,
        payment.PostId,
        payment.Purpose,
        payment.Amount,
        payment.Currency,
        payment.Status,
        payment.ReceiptUrl,
        payment.CreatedAt,
        payment.CompletedAt);

    private static EntitlementResponse MapEntitlement(Entitlement entitlement, DateTimeOffset now) => new(
        entitlement.EntitlementId,
        entitlement.CreatorId,
        entitlement.PostId,
        entitlement.AccessType,
        entitlement.StartsAt,
        entitlement.ExpiresAt,
        entitlement.IsActive(now));

    private sealed record PaymentConfirmedEvent(
        string PaymentId,
        string UserId,
        PaymentPurpose Purpose,
        decimal Amount,
        string Currency);
}
