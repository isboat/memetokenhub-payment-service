using System.Net;
using MemeTokenHub.PaymentService.Api.Contracts;
using MemeTokenHub.PaymentService.Api.Domain;

namespace MemeTokenHub.PaymentService.Api.Services;

public sealed class ResourceValidationService(IHttpClientFactory httpClientFactory) : IResourceValidationService
{
    public async Task ValidateAsync(CreateCheckoutRequest request, CancellationToken cancellationToken)
    {
        List<(string ClientName, string Path)> resources = [];

        if (!string.IsNullOrWhiteSpace(request.TokenId))
        {
            resources.Add(("TokenService", $"api/tokens/{Uri.EscapeDataString(request.TokenId)}"));
        }

        if (!string.IsNullOrWhiteSpace(request.CreatorId))
        {
            resources.Add(("UserService", $"api/users/{Uri.EscapeDataString(request.CreatorId)}"));
        }

        if (request.Purpose == PaymentPurpose.PremiumPost && !string.IsNullOrWhiteSpace(request.PostId))
        {
            resources.Add(("SocialService", $"api/social/posts/{Uri.EscapeDataString(request.PostId)}"));
        }

        ValidateRequiredReferences(request);

        foreach ((string clientName, string path) in resources)
        {
            HttpResponseMessage response = await httpClientFactory.CreateClient(clientName).GetAsync(path, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new KeyNotFoundException($"Referenced resource '{path}' was not found.");
            }

            response.EnsureSuccessStatusCode();
        }
    }

    private static void ValidateRequiredReferences(CreateCheckoutRequest request)
    {
        if (request.Purpose == PaymentPurpose.TokenPurchase && string.IsNullOrWhiteSpace(request.TokenId))
        {
            throw new ArgumentException("A tokenId is required for token purchases.", nameof(request));
        }

        if (request.Purpose is PaymentPurpose.CreatorSubscription or PaymentPurpose.Tip or PaymentPurpose.PremiumPost
            && string.IsNullOrWhiteSpace(request.CreatorId))
        {
            throw new ArgumentException("A creatorId is required for creator payments.", nameof(request));
        }

        if (request.Purpose == PaymentPurpose.PremiumPost && string.IsNullOrWhiteSpace(request.PostId))
        {
            throw new ArgumentException("A postId is required for premium-post purchases.", nameof(request));
        }
    }
}
