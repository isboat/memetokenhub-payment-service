using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MemeTokenHub.PaymentService.Api.Health;

public sealed class EndpointHealthCheck(IHttpClientFactory clientFactory, string clientName, string path) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using HttpResponseMessage response = await clientFactory.CreateClient(clientName).GetAsync(path, cancellationToken);
            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy($"{clientName} is reachable.")
                : HealthCheckResult.Unhealthy($"{clientName} returned HTTP {(int)response.StatusCode}.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy($"{clientName} is unavailable.", exception);
        }
    }
}
