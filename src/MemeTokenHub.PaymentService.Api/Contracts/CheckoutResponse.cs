namespace MemeTokenHub.PaymentService.Api.Contracts;

public sealed record CheckoutResponse(string PaymentId, string CheckoutId, Uri CheckoutUrl, decimal Amount, string Currency);
