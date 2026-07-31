using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MemeTokenHub.PaymentService.Api.Domain;

public sealed class Entitlement
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; init; }

    public required string EntitlementId { get; init; }
    public required string UserId { get; init; }
    public required string PaymentId { get; init; }
    public required string CreatorId { get; init; }
    public string? PostId { get; init; }
    public required string AccessType { get; init; }
    public DateTimeOffset StartsAt { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }

    public bool IsActive(DateTimeOffset now) => StartsAt <= now && (ExpiresAt is null || ExpiresAt > now);
}
