using Elephanta.Application.Features.Payments.DTOs;

namespace Elephanta.Application.Features.Payments.Interfaces;

public interface IRazorPaymentService
{
    Task<RazorPaymentOrderResponse> CreateOrderAsync(
        decimal amount,
        string currency,
        string receipt,
        IReadOnlyDictionary<string, string?>? notes = null,
        CancellationToken cancellationToken = default);

    Task<bool> VerifyPaymentSignature(string orderId, string paymentId, string signature);
}
