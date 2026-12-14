using Elephanta.Application.Features.Payments.Interfaces;
using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;
using Elephanta.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Elephanta.Infrastructure.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly ElephantaDbContext _db;

    public PaymentRepository(ElephantaDbContext db)
    {
        _db = db;
    }

    public async Task<Payment> AddAsync(Payment payment)
    {
        ArgumentNullException.ThrowIfNull(payment);

        if (payment.Id == Guid.Empty)
        {
            payment.Id = Guid.NewGuid();
        }

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();
        return payment;
    }

    public async Task UpdateAsync(Payment payment)
    {
        ArgumentNullException.ThrowIfNull(payment);

        _db.Payments.Update(payment);
        await _db.SaveChangesAsync();
    }

    public Task<Payment?> GetByIdAsync(Guid id)
    {
        return _db.Payments.FirstOrDefaultAsync(payment => payment.Id == id);
    }

    public Task<Payment?> GetByOrderIdAsync(Guid orderId)
    {
        return _db.Payments.FirstOrDefaultAsync(payment => payment.OrderId == orderId);
    }

    public Task<Payment?> GetByProviderOrderIdAsync(string providerOrderId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerOrderId);

        return _db.Payments.FirstOrDefaultAsync(payment => payment.ProviderOrderId == providerOrderId);
    }

    public async Task<bool> TryMarkPaidAsync(
        string providerOrderId,
        string providerPaymentId,
        string? providerSignature,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerOrderId);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerPaymentId);

        var now = DateTime.UtcNow;
        var updatedCount = await _db.Payments
            .Where(payment => payment.ProviderOrderId == providerOrderId &&
                payment.PaymentMethod == PaymentMethod.Prepaid &&
                payment.Status != PaymentStatus.Paid)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(payment => payment.Status, PaymentStatus.Paid)
                .SetProperty(payment => payment.ProviderReference, providerPaymentId)
                .SetProperty(payment => payment.ProviderSignature, providerSignature)
                .SetProperty(payment => payment.PaidAt, now)
                .SetProperty(payment => payment.UpdatedAt, now), cancellationToken);

        return updatedCount == 1;
    }

    public Task<PaymentStatus?> GetStatusByProviderOrderIdAsync(
        string providerOrderId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerOrderId);

        return _db.Payments
            .AsNoTracking()
            .Where(payment => payment.ProviderOrderId == providerOrderId)
            .Select(payment => (PaymentStatus?)payment.Status)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
