using System.ComponentModel.DataAnnotations;
using MemeTokenHub.PaymentService.Api.Domain;

namespace MemeTokenHub.PaymentService.Api.Contracts;

public sealed class CreateCheckoutRequest
{
    public PaymentPurpose Purpose { get; init; } = PaymentPurpose.TokenPurchase;
    public string? TokenId { get; init; }
    public string? CreatorId { get; init; }
    public string? PostId { get; init; }

    [Required]
    [StringLength(3, MinimumLength = 3)]
    public required string Currency { get; init; }
}
