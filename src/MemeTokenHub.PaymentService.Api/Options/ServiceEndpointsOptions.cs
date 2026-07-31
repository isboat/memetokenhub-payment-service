namespace MemeTokenHub.PaymentService.Api.Options;

public sealed class ServiceEndpointsOptions
{
    public const string SectionName = "ServiceEndpoints";
    public required Uri UserService { get; init; }
    public required Uri TokenService { get; init; }
    public required Uri SocialService { get; init; }
}
