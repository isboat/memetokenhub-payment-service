using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;

namespace MemeTokenHub.PaymentService.ContractTests;

public sealed class SwaggerContractTests
{
    [Test]
    public async Task SwaggerDocumentContainsRequiredPaymentOperationsAndBearerScheme()
    {
        await using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/swagger/v1/swagger.json");
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        JsonElement paths = document.RootElement.GetProperty("paths");
        JsonElement securitySchemes = document.RootElement.GetProperty("components").GetProperty("securitySchemes");

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(paths.TryGetProperty("/api/payments/checkout", out _), Is.True);
            Assert.That(paths.TryGetProperty("/api/payments/confirm", out _), Is.True);
            Assert.That(paths.TryGetProperty("/api/payments/me/entitlements", out _), Is.True);
            Assert.That(securitySchemes.TryGetProperty("Bearer", out _), Is.True);
        });
    }
}
