using Elephanta.Application.Features.Payments.DTOs;

namespace Elephanta.Application.Features.Payments.Interfaces;

public interface IPaymentService
{
    Task<RazorPaymentOrderResponse> CreateOrderAsync(
        decimal amount,
        string currency,
        string receipt,
        IReadOnlyDictionary<string, string?>? notes = null,
        CancellationToken cancellationToken = default);

    Task<bool> VerifyPaymentSignature(string orderId, string paymentId, string signature);

    Task<RazorPaymentRefundResponse> RefundPaymentAsync(
        string paymentId,
        long amount,
        CancellationToken cancellationToken = default);

    Task<PaymentRefundOperationResult> RefundPaymentAsync(
        Guid paymentId,
        long amount,
        Guid? changedByUserId,
        CancellationToken cancellationToken = default);
}
