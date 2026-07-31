using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MemeTokenHub.PaymentService.Api.Domain;

public sealed class Payment
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; init; }

    public required string PaymentId { get; init; }
    public required string UserId { get; init; }
    public string? TokenId { get; init; }
    public string? CreatorId { get; init; }
    public string? PostId { get; init; }
    public PaymentPurpose Purpose { get; init; }
    public decimal Amount { get; init; }
    public decimal PlatformFee { get; init; }
    public decimal CreatorAmount { get; init; }
    public required string Currency { get; init; }
    public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;
    public required string CheckoutId { get; init; }
    public required string CheckoutUrl { get; init; }
    public string? HelioTransactionId { get; private set; }
    public string? ReceiptUrl { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public void Confirm(string transactionId, string? receiptUrl, DateTimeOffset completedAt)
    {
        if (Status == PaymentStatus.Completed)
        {
            return;
        }

        Status = PaymentStatus.Completed;
        HelioTransactionId = transactionId;
        ReceiptUrl = receiptUrl;
        CompletedAt = completedAt;
    }
}
