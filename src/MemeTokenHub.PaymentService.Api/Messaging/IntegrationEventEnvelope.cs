using System.Text.Json;

namespace MemeTokenHub.PaymentService.Api.Messaging;

public sealed record IntegrationEventEnvelope(
    Guid EventId,
    string EventType,
    int SchemaVersion,
    DateTimeOffset OccurredAt,
    string CorrelationId,
    string Producer,
    string SubjectId,
    JsonElement Payload);
