namespace MemeTokenHub.PaymentService.Api.Options;

public sealed class HelioOptions
{
    public const string SectionName = "Helio";
    public required Uri BaseUrl { get; init; }
    public required string ApiKey { get; init; }
    public required string WebhookSecret { get; init; }
}
