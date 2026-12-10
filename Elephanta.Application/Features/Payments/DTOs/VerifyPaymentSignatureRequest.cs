using System.ComponentModel.DataAnnotations;

namespace Elephanta.Application.Features.Payments.DTOs;

public sealed class VerifyPaymentSignatureRequest
{
    [Required]
    public string OrderId { get; set; } = string.Empty;

    [Required]
    public string PaymentId { get; set; } = string.Empty;

    [Required]
    public string Signature { get; set; } = string.Empty;
}
