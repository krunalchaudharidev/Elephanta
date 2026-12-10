using Elephanta.Application.Features.Payments.Interfaces;
using Elephanta.Domain.Entities;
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
}
