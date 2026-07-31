namespace MemeTokenHub.PaymentService.Api.Contracts;

public sealed record EntitlementDecisionResponse(bool IsEntitled, DateTimeOffset? ExpiresAt);
