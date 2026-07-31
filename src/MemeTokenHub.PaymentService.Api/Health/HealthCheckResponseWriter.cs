using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MemeTokenHub.PaymentService.Api.Health;

public static class HealthCheckResponseWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static HealthCheckOptions Options(string? tag = null) => new()
    {
        Predicate = tag is null ? _ => true : registration => registration.Tags.Contains(tag),
        ResponseWriter = WriteAsync
    };

    private static Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        HealthResponse response = new(
            report.Status.ToString(),
            report.TotalDuration,
            report.Entries.Select(entry => new HealthDependency(
                entry.Key,
                entry.Value.Status.ToString(),
                entry.Value.Description,
                entry.Value.Duration)).ToArray());
        return context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }

    private sealed record HealthResponse(string Status, TimeSpan TotalDuration, IReadOnlyCollection<HealthDependency> Dependencies);
    private sealed record HealthDependency(string Name, string Status, string? Description, TimeSpan Duration);
}
