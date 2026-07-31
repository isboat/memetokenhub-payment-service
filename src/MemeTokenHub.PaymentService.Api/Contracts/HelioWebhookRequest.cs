using System.ComponentModel.DataAnnotations;

namespace MemeTokenHub.PaymentService.Api.Contracts;

public sealed class HelioWebhookRequest
{
    [Required]
    public required string EventId { get; init; }

    [Required]
    public required string CheckoutId { get; init; }

    [Required]
    public required string TransactionId { get; init; }

    public string? ReceiptUrl { get; init; }
}
