using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;

namespace MemeTokenHub.PaymentService.IntegrationTests;

public sealed class HealthEndpointTests
{
    [Test]
    public async Task LiveEndpointReturnsDashboardFriendlyHealthResponse()
    {
        await using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
        using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = true });

        using HttpResponseMessage response = await client.GetAsync("/health/live");
        string content = await response.Content.ReadAsStringAsync();
        using JsonDocument document = JsonDocument.Parse(content);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(document.RootElement.GetProperty("status").GetString(), Is.EqualTo("Healthy"));
            Assert.That(document.RootElement.GetProperty("dependencies").GetArrayLength(), Is.EqualTo(1));
        });
    }
}
