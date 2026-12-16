using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;
using Elephanta.Application.Common;

namespace Elephanta.Application.Features.Orders.Interfaces;

public interface IOrderRepository
{
    Task<Order> AddAsync(Order order);

    Task UpdateAsync(Order order);

    Task<Order?> GetByIdWithDetailsAsync(Guid id);

    Task<List<Order>> GetByUserIdAsync(
        Guid userId,
        IReadOnlyCollection<OrderStatus>? statuses = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Order>> GetOrdersAsync(
        int pageNumber,
        int pageSize,
        IReadOnlyCollection<OrderStatus>? statuses = null,
        CancellationToken cancellationToken = default);

    Task<List<OfferUsage>> GetOfferUsagesByOrderIdAsync(
        Guid orderId,
        CancellationToken cancellationToken = default);

    Task<List<OfferUsage>> GetOfferUsagesByOrderIdsAsync(
        IReadOnlyCollection<Guid> orderIds,
        CancellationToken cancellationToken = default);

    Task<bool> TryCancelPendingOrderAsync(
        Guid orderId,
        OrderStatusHistory statusHistory,
        DateTime updatedAt,
        CancellationToken cancellationToken = default);

    Task<bool> TryConfirmPendingOrderAsync(
        Guid orderId,
        OrderStatusHistory statusHistory,
        DateTime updatedAt,
        CancellationToken cancellationToken = default);

    Task<List<Order>> GetPendingOrdersAsync(
        Guid? userId,
        string? guestEmail,
        string? guestPhoneNumber,
        CancellationToken cancellationToken = default);
}
