using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;

namespace Elephanta.Application.Features.Payments.Interfaces;

public interface IPaymentRepository
{
    Task<Payment> AddAsync(Payment payment);

    Task UpdateAsync(Payment payment);

    Task<Payment?> GetByIdAsync(Guid id);

    Task<Payment?> GetByOrderIdAsync(Guid orderId);

    Task<Payment?> GetByProviderOrderIdAsync(string providerOrderId);

    Task<bool> TryMarkPaidAsync(
        string providerOrderId,
        string providerPaymentId,
        string? providerSignature,
        CancellationToken cancellationToken = default);

    Task<PaymentStatus?> GetStatusByProviderOrderIdAsync(
        string providerOrderId,
        CancellationToken cancellationToken = default);
}
