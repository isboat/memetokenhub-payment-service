using System.Security.Claims;
using System.Text.Json;
using MemeTokenHub.PaymentService.Api.Contracts;
using MemeTokenHub.PaymentService.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace MemeTokenHub.PaymentService.Api.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController(IPaymentService paymentService) : ControllerBase
{
    private static readonly JsonSerializerOptions WebhookJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>Creates a Helio checkout for a server-validated token purchase.</summary>
    /// <param name="request">The requested product references and currency.</param>
    /// <param name="cancellationToken">Cancels the operation when the request is aborted.</param>
    /// <returns>The provider checkout session and authoritative price.</returns>
    [Authorize]
    [HttpPost("checkout")]
    [SwaggerOperation(Summary = "Create a token checkout")]
    [ProducesResponseType<CheckoutResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CheckoutResponse>> CreateCheckout(
        CreateCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        CheckoutResponse checkout = await CreateCheckoutCoreAsync(request, cancellationToken);
        return Created($"api/payments/{checkout.PaymentId}", checkout);
    }

    /// <summary>Creates a Helio checkout for a creator subscription, tip, or premium post.</summary>
    [Authorize]
    [HttpPost("creator-checkout")]
    [SwaggerOperation(Summary = "Create a creator checkout")]
    [ProducesResponseType<CheckoutResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CheckoutResponse>> CreateCreatorCheckout(
        CreateCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        CheckoutResponse checkout = await CreateCheckoutCoreAsync(request, cancellationToken);
        return Created($"api/payments/{checkout.PaymentId}", checkout);
    }

    /// <summary>Processes a signed, idempotent Helio payment-confirmation webhook.</summary>
    [AllowAnonymous]
    [HttpPost("confirm")]
    [SwaggerOperation(Summary = "Confirm a payment from Helio")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Confirm(CancellationToken cancellationToken)
    {
        Request.EnableBuffering();
        using StreamReader reader = new(Request.Body, leaveOpen: true);
        string rawPayload = await reader.ReadToEndAsync(cancellationToken);
        Request.Body.Position = 0;
        HelioWebhookRequest request = JsonSerializer.Deserialize<HelioWebhookRequest>(rawPayload, WebhookJsonOptions)
            ?? throw new BadHttpRequestException("A webhook payload is required.");
        string signature = Request.Headers["Helio-Signature"].ToString();
        string correlationId = HttpContext.TraceIdentifier;
        await paymentService.ConfirmPaymentAsync(request, signature, rawPayload, correlationId, cancellationToken);
        return NoContent();
    }

    /// <summary>Returns a paginated payment history for the authenticated user.</summary>
    [Authorize]
    [HttpGet("me/history")]
    [SwaggerOperation(Summary = "Get my payment history")]
    public Task<PagedResponse<PaymentResponse>> GetHistory(
        [FromQuery] int limit = 20,
        [FromQuery] int offset = 0,
        CancellationToken cancellationToken = default) =>
        paymentService.GetHistoryAsync(GetUserId(), Math.Clamp(limit, 1, 100), Math.Max(offset, 0), cancellationToken);

    /// <summary>Returns paid-access entitlements for the authenticated user.</summary>
    [Authorize]
    [HttpGet("me/entitlements")]
    [SwaggerOperation(Summary = "Get my entitlements")]
    public Task<IReadOnlyCollection<EntitlementResponse>> GetEntitlements(
        [FromQuery] string? creatorId,
        [FromQuery] string? postId,
        CancellationToken cancellationToken) =>
        paymentService.GetEntitlementsAsync(GetUserId(), creatorId, postId, cancellationToken);

    /// <summary>Returns an entitlement decision for an authenticated internal service.</summary>
    [Authorize]
    [HttpGet("entitlement-decisions")]
    [SwaggerOperation(Summary = "Decide whether a user has paid access")]
    public Task<EntitlementDecisionResponse> DecideEntitlement(
        [FromQuery] string userId,
        [FromQuery] string creatorId,
        [FromQuery] string? postId,
        CancellationToken cancellationToken) =>
        paymentService.DecideEntitlementAsync(userId, creatorId, postId, cancellationToken);

    private async Task<CheckoutResponse> CreateCheckoutCoreAsync(CreateCheckoutRequest request, CancellationToken cancellationToken)
    {
        string idempotencyKey = Request.Headers["Idempotency-Key"].ToString();
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new BadHttpRequestException("The Idempotency-Key header is required.");
        }

        return await paymentService.CreateCheckoutAsync(GetUserId(), request, idempotencyKey, cancellationToken);
    }

    private string GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub")
        ?? throw new UnauthorizedAccessException("The authenticated subject is missing.");
}
