using MemeTokenHub.PaymentService.Api.Domain;

namespace MemeTokenHub.PaymentService.Api.Contracts;

public sealed record PaymentResponse(
    string PaymentId,
    string UserId,
    string? TokenId,
    string? CreatorId,
    string? PostId,
    PaymentPurpose Purpose,
    decimal Amount,
    string Currency,
    PaymentStatus Status,
    string? ReceiptUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt);
