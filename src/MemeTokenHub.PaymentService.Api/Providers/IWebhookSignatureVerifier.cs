namespace MemeTokenHub.PaymentService.Api.Providers;

public interface IWebhookSignatureVerifier
{
    bool IsValid(string rawPayload, string signature);
}
