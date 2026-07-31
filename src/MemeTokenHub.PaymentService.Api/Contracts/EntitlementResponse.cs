namespace MemeTokenHub.PaymentService.Api.Contracts;

public sealed record EntitlementResponse(
    string EntitlementId,
    string CreatorId,
    string? PostId,
    string AccessType,
    DateTimeOffset StartsAt,
    DateTimeOffset? ExpiresAt,
    bool IsActive);
