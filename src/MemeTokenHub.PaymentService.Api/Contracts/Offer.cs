namespace MemeTokenHub.PaymentService.Api.Contracts;

public sealed record Offer(decimal Amount, string Currency, decimal PlatformFee, decimal CreatorAmount);
