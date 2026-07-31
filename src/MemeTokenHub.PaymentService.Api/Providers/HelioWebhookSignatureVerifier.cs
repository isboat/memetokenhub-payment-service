using System.Security.Cryptography;
using System.Text;
using MemeTokenHub.PaymentService.Api.Options;
using Microsoft.Extensions.Options;

namespace MemeTokenHub.PaymentService.Api.Providers;

public sealed class HelioWebhookSignatureVerifier(IOptions<HelioOptions> options) : IWebhookSignatureVerifier
{
    public bool IsValid(string rawPayload, string signature)
    {
        byte[] secret = Encoding.UTF8.GetBytes(options.Value.WebhookSecret);
        byte[] payload = Encoding.UTF8.GetBytes(rawPayload);
        byte[] expected = HMACSHA256.HashData(secret, payload);
        return TryDecodeSignature(signature, out byte[]? supplied)
            && CryptographicOperations.FixedTimeEquals(expected, supplied);
    }

    private static bool TryDecodeSignature(string signature, out byte[]? decoded)
    {
        try
        {
            decoded = Convert.FromHexString(signature);
            return true;
        }
        catch (FormatException)
        {
            decoded = null;
            return false;
        }
    }
}
