using Elephanta.Domain.Entities;

namespace Elephanta.Application.Features.Payments.Interfaces;

public interface IPaymentRepository
{
    Task<Payment> AddAsync(Payment payment);

    Task UpdateAsync(Payment payment);

    Task<Payment?> GetByIdAsync(Guid id);

    Task<Payment?> GetByOrderIdAsync(Guid orderId);

    Task<Payment?> GetByProviderOrderIdAsync(string providerOrderId);
}
