using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MemeTokenHub.PaymentService.Api.Health;

public sealed class ServiceBusHealthCheck(ServiceBusAdministrationClient client, string topicName) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await client.GetTopicRuntimePropertiesAsync(topicName, cancellationToken);
            return HealthCheckResult.Healthy("Azure Service Bus is reachable.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("Azure Service Bus is unavailable.", exception);
        }
    }
}
