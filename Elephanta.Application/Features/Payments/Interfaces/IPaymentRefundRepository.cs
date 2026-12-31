using Elephanta.Domain.Entities;

namespace Elephanta.Application.Features.Payments.Interfaces;

public interface IPaymentRefundRepository
{
    Task<bool> TryAddPendingAsync(
        PaymentRefund refund,
        long maximumRefundAmount,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        PaymentRefund refund,
        CancellationToken cancellationToken = default);
}
