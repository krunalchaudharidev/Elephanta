using Microsoft.EntityFrameworkCore;
using Elephanta.Application.Common;
using Elephanta.Application.Features.Orders.Interfaces;
using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;
using Elephanta.Infrastructure.Persistence;

namespace Elephanta.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly ElephantaDbContext _db;

    public OrderRepository(ElephantaDbContext db)
    {
        _db = db;
    }

    public async Task<Order> AddAsync(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (order.Id == Guid.Empty)
        {
            order.Id = Guid.NewGuid();
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        return order;
    }

    public async Task UpdateAsync(Order order)
    {
        if (_db.Entry(order).State == EntityState.Detached)
        {
            _db.Orders.Update(order);
        }

        await _db.SaveChangesAsync();
    }

    public Task<Order?> GetByIdWithDetailsAsync(Guid id)
    {
        return _db.Orders
            .Include(order => order.Items)
            .Include(order => order.Addresses)
            .Include(order => order.Payments)
            .Include(order => order.User)
            .Include(order => order.OrderShipments)
            .Include(order => order.StatusHistory)
            .FirstOrDefaultAsync(order => order.Id == id);
    }

    public async Task<List<Order>> GetByUserIdAsync(
        Guid userId,
        IReadOnlyCollection<OrderStatus>? statuses = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Orders.Where(order => order.UserId == userId);
        if (statuses is not null)
        {
            if (statuses.Count == 0)
            {
                return [];
            }

            query = query.Where(order => statuses.Contains(order.Status));
        }

        return await query
            .AsNoTracking()
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<Order>> GetOrdersAsync(
        int pageNumber,
        int pageSize,
        IReadOnlyCollection<OrderStatus>? statuses = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Orders.AsNoTracking();
        if (statuses is not null)
        {
            if (statuses.Count == 0)
            {
                return new PagedResult<Order>
                {
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }

            query = query.Where(order => statuses.Contains(order.Status));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(order => order.User)
            .Include(order => order.Addresses)
            .OrderByDescending(order => order.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Order>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public Task<List<OfferUsage>> GetOfferUsagesByOrderIdAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        return _db.OfferUsages
            .AsNoTracking()
            .Include(usage => usage.Offer)
            .Where(usage => usage.OrderId == orderId)
            .OrderBy(usage => usage.UsedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<List<OfferUsage>> GetOfferUsagesByOrderIdsAsync(
        IReadOnlyCollection<Guid> orderIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(orderIds);
        if (orderIds.Count == 0)
        {
            return Task.FromResult(new List<OfferUsage>());
        }

        return _db.OfferUsages
            .AsNoTracking()
            .Include(usage => usage.Offer)
            .Where(usage => usage.OrderId.HasValue && orderIds.Contains(usage.OrderId.Value))
            .OrderBy(usage => usage.UsedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TryCancelPendingOrderAsync(
        Guid orderId,
        OrderStatusHistory statusHistory,
        DateTime updatedAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(statusHistory);

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var updatedCount = await _db.Orders
            .Where(order => order.Id == orderId && order.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(order => order.Status, OrderStatus.Cancelled)
                .SetProperty(order => order.CartId, (Guid?)null)
                .SetProperty(order => order.OfferId, (Guid?)null)
                .SetProperty(order => order.UpdatedAt, updatedAt), cancellationToken);

        if (updatedCount == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        _db.OrderStatusHistories.Add(statusHistory);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> TryConfirmPendingOrderAsync(
        Guid orderId,
        OrderStatusHistory statusHistory,
        DateTime updatedAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(statusHistory);

        var updatedCount = await _db.Orders
            .Where(order => order.Id == orderId && order.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(order => order.Status, OrderStatus.Confirmed)
                .SetProperty(order => order.CartId, (Guid?)null)
                .SetProperty(order => order.UpdatedAt, updatedAt), cancellationToken);

        if (updatedCount == 0)
        {
            return false;
        }

        _db.OrderStatusHistories.Add(statusHistory);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<List<Order>> GetPendingOrdersAsync(
        Guid? userId,
        string? guestEmail,
        string? guestPhoneNumber,
        CancellationToken cancellationToken = default)
    {
        var normalizedGuestEmail = guestEmail?.Trim();
        var normalizedGuestPhoneNumber = guestPhoneNumber?.Trim();
        var hasGuestEmail = !string.IsNullOrWhiteSpace(normalizedGuestEmail);
        var hasGuestPhoneNumber = !string.IsNullOrWhiteSpace(normalizedGuestPhoneNumber);
        if (!userId.HasValue && !hasGuestEmail && !hasGuestPhoneNumber)
        {
            return [];
        }

        var query = _db.Orders
            .Where(order => order.Status == OrderStatus.Pending);

        if (userId.HasValue)
        {
            query = query.Where(order => order.UserId == userId);
        }
        else
        {
            query = query.Where(order => order.UserId == null &&
                ((hasGuestEmail && order.GuestEmail == normalizedGuestEmail) ||
                 (hasGuestPhoneNumber && order.GuestPhoneNumber == normalizedGuestPhoneNumber)));
        }

        return await query
            .AsNoTracking()
            .AsSplitQuery()
            .Include(order => order.Items)
            .Include(order => order.Addresses)
            .Include(order => order.Payments)
            .ToListAsync(cancellationToken);
    }
}
