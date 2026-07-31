namespace MemeTokenHub.PaymentService.Api.Options;

public sealed class ServiceBusOptions
{
    public const string SectionName = "ServiceBus";
    public required string ConnectionString { get; init; }
    public string TopicName { get; init; } = "payment-events";
}
