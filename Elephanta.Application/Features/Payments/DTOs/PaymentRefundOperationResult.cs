namespace Elephanta.Application.Features.Payments.DTOs;

public enum PaymentRefundOutcome
{
    Succeeded,
    InvalidRequest,
    PaymentNotFound,
    Conflict,
    ProviderFailure
}

public sealed class PaymentRefundOperationResult
{
    public PaymentRefundOutcome Outcome { get; init; }

    public string? Message { get; init; }

    public RazorPaymentRefundResponse? Refund { get; init; }
}
