using System.Data;
using Elephanta.Application.Features.Payments.Interfaces;
using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;
using Elephanta.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Elephanta.Infrastructure.Repositories;

public sealed class PaymentRefundRepository : IPaymentRefundRepository
{
    private readonly ElephantaDbContext _db;

    public PaymentRefundRepository(ElephantaDbContext db)
    {
        _db = db;
    }

    public async Task<bool> TryAddPendingAsync(
        PaymentRefund refund,
        long maximumRefundAmount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(refund);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumRefundAmount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(refund.Amount);

        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var refundedAmount = await _db.PaymentRefunds
            .Where(existingRefund => existingRefund.PaymentId == refund.PaymentId &&
                existingRefund.Status != PaymentRefundStatus.Failed)
            .SumAsync(existingRefund => (long?)existingRefund.Amount, cancellationToken) ?? 0;

        if (refund.Amount > maximumRefundAmount - refundedAmount)
        {
            return false;
        }

        if (refund.Id == Guid.Empty)
        {
            refund.Id = Guid.NewGuid();
        }

        _db.PaymentRefunds.Add(refund);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task UpdateAsync(
        PaymentRefund refund,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(refund);
        if (_db.Entry(refund).State == EntityState.Detached)
        {
            _db.PaymentRefunds.Update(refund);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
