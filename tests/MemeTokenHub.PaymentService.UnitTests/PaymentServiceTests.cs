using MemeTokenHub.PaymentService.Api.Contracts;
using MemeTokenHub.PaymentService.Api.Domain;
using MemeTokenHub.PaymentService.Api.Providers;
using MemeTokenHub.PaymentService.Api.Repositories;
using MemeTokenHub.PaymentService.Api.Services;
using NSubstitute;
using PaymentApplicationService = MemeTokenHub.PaymentService.Api.Services.PaymentService;

namespace MemeTokenHub.PaymentService.UnitTests;

public sealed class PaymentServiceTests
{
    private readonly IPaymentRepository paymentRepository = Substitute.For<IPaymentRepository>();
    private readonly IEntitlementRepository entitlementRepository = Substitute.For<IEntitlementRepository>();
    private readonly IOfferService offerService = Substitute.For<IOfferService>();
    private readonly IResourceValidationService validationService = Substitute.For<IResourceValidationService>();
    private readonly IHelioClient helioClient = Substitute.For<IHelioClient>();
    private readonly IWebhookSignatureVerifier signatureVerifier = Substitute.For<IWebhookSignatureVerifier>();
    private readonly DateTimeOffset now = new(2026, 7, 31, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task CreateCheckoutAsyncUsesServerOwnedOfferAndPersistsPendingPayment()
    {
        CreateCheckoutRequest request = new() { TokenId = "token-1", Currency = "usd" };
        Offer offer = new(10m, "USD", 0.5m, 9.5m);
        offerService.ResolveAsync(request, Arg.Any<CancellationToken>()).Returns(offer);
        helioClient.CreateCheckoutAsync(Arg.Any<string>(), offer, request, Arg.Any<CancellationToken>())
            .Returns(new HelioCheckout("checkout-1", new Uri("https://checkout.hel.io/checkout-1")));
        PaymentApplicationService service = CreateService();

        CheckoutResponse response = await service.CreateCheckoutAsync("user-1", request, "key-1", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Amount, Is.EqualTo(10m));
            Assert.That(response.Currency, Is.EqualTo("USD"));
            Assert.That(response.CheckoutId, Is.EqualTo("checkout-1"));
        });
        await paymentRepository.Received(1).AddAsync(
            Arg.Is<Payment>(payment => payment != null && payment.UserId == "user-1" && payment.Status == PaymentStatus.Pending),
            "key-1",
            Arg.Any<CancellationToken>());
    }

    [Test]
    public void ConfirmPaymentAsyncRejectsInvalidWebhookSignature()
    {
        signatureVerifier.IsValid("payload", "bad-signature").Returns(false);
        PaymentApplicationService service = CreateService();
        HelioWebhookRequest request = new() { EventId = "event-1", CheckoutId = "checkout-1", TransactionId = "transaction-1" };

        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.ConfirmPaymentAsync(request, "bad-signature", "payload", "correlation-1", CancellationToken.None));
    }

    [Test]
    public async Task ConfirmPaymentAsyncCreatesSubscriptionEntitlementAndOutboxMessage()
    {
        Payment payment = new()
        {
            PaymentId = "payment-1",
            UserId = "user-1",
            CreatorId = "creator-1",
            Purpose = PaymentPurpose.CreatorSubscription,
            Amount = 5m,
            PlatformFee = 0.25m,
            CreatorAmount = 4.75m,
            Currency = "USD",
            CheckoutId = "checkout-1",
            CreatedAt = now
        };
        signatureVerifier.IsValid("payload", "signature").Returns(true);
        paymentRepository.FindByCheckoutIdAsync("checkout-1", Arg.Any<CancellationToken>()).Returns(payment);
        PaymentApplicationService service = CreateService();
        HelioWebhookRequest request = new() { EventId = "event-1", CheckoutId = "checkout-1", TransactionId = "transaction-1" };

        await service.ConfirmPaymentAsync(request, "signature", "payload", "correlation-1", CancellationToken.None);

        await paymentRepository.Received(1).ConfirmAsync(
            Arg.Is<Payment>(item => item != null && item.Status == PaymentStatus.Completed),
            Arg.Is<Entitlement>(item => item != null && item.CreatorId == "creator-1" && item.ExpiresAt == now.AddMonths(1)),
            Arg.Is<OutboxMessage>(item => item != null && item.EventType == "PaymentConfirmed" && item.CorrelationId == "correlation-1"),
            "event-1",
            Arg.Any<CancellationToken>());
    }

    private PaymentApplicationService CreateService() => new(
        paymentRepository,
        entitlementRepository,
        offerService,
        validationService,
        helioClient,
        signatureVerifier,
        new FixedTimeProvider(now));

    private sealed class FixedTimeProvider(DateTimeOffset value) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => value;
    }
}
