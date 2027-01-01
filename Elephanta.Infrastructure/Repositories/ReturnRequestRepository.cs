using System.Data;
using Elephanta.Application.Common;
using Elephanta.Application.Features.Orders.Interfaces;
using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;
using Elephanta.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Elephanta.Infrastructure.Repositories;

public class ReturnRequestRepository : IReturnRequestRepository
{
    private readonly ElephantaDbContext _db;

    public ReturnRequestRepository(ElephantaDbContext db)
    {
        _db = db;
    }

    public Task<Order?> GetOrderForReturnAsync(
        Guid orderId,
        Guid? userId,
        string? guestEmail,
        string? guestPhoneNumber,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Orders
            .Include(order => order.Items)
                .ThenInclude(item => item.Product)
            .Include(order => order.Payments)
            .Include(order => order.OrderShipments)
            .Where(order => order.Id == orderId);

        if (userId.HasValue)
        {
            query = query.Where(order => order.UserId == userId.Value);
        }
        else
        {
            var normalizedGuestEmail = guestEmail?.Trim().ToLowerInvariant();
            var normalizedGuestPhoneNumber = guestPhoneNumber is null
                ? null
                : new string(guestPhoneNumber.Where(char.IsDigit).ToArray());
            var hasGuestEmail = !string.IsNullOrWhiteSpace(normalizedGuestEmail);
            var hasGuestPhoneNumber = !string.IsNullOrWhiteSpace(normalizedGuestPhoneNumber);

            if (!hasGuestEmail && !hasGuestPhoneNumber)
            {
                return Task.FromResult<Order?>(null);
            }

            query = query.Where(order => order.UserId == null &&
                ((hasGuestEmail && order.GuestEmail != null && order.GuestEmail.ToLower() == normalizedGuestEmail) ||
                 (hasGuestPhoneNumber && order.GuestPhoneNumber == normalizedGuestPhoneNumber)));
        }

        return query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> TryAddAsync(
        ReturnRequest returnRequest,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(returnRequest);

        var items = returnRequest.Items.ToList();
        if (items.Count == 0 || items.Any(item => item.Quantity <= 0) ||
            items.Select(item => item.OrderItemId).Distinct().Count() != items.Count)
        {
            return false;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var orderCanBeReturned = await _db.Orders.AnyAsync(
            order => order.Id == returnRequest.OrderId &&
                     order.Status == OrderStatus.Delivered,
            cancellationToken);
        if (!orderCanBeReturned)
        {
            return false;
        }

        var orderItemIds = items.Select(item => item.OrderItemId).ToArray();
        var orderItemDetails = await _db.OrderItems
            .Where(item => item.OrderId == returnRequest.OrderId && orderItemIds.Contains(item.Id))
            .Select(item => new
            {
                item.Id,
                item.Quantity,
                IsNonReturnableItem = item.Product != null && item.Product.IsNonReturnableItem
            })
            .ToDictionaryAsync(item => item.Id, cancellationToken);

        if (orderItemDetails.Count != orderItemIds.Length ||
            orderItemDetails.Values.Any(item => item.IsNonReturnableItem))
        {
            return false;
        }

        var previouslyRequestedQuantities = await _db.ReturnRequestItems
            .Where(item => orderItemIds.Contains(item.OrderItemId) &&
                           item.ReturnRequest.OrderId == returnRequest.OrderId &&
                           item.ReturnRequest.Status != ReturnRequestStatus.Rejected &&
                           item.ItemStatus != ReturnRequestItemStatus.Rejected &&
                           item.ItemStatus != ReturnRequestItemStatus.QCFailed)
            .GroupBy(item => item.OrderItemId)
            .Select(group => new { OrderItemId = group.Key, Quantity = group.Sum(item => item.Quantity) })
            .ToDictionaryAsync(item => item.OrderItemId, item => item.Quantity, cancellationToken);

        if (items.Any(item => item.Quantity >
                              orderItemDetails[item.OrderItemId].Quantity -
                              previouslyRequestedQuantities.GetValueOrDefault(item.OrderItemId)))
        {
            return false;
        }

        _db.ReturnRequests.Add(returnRequest);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> AreProofMediaIdsValidAsync(
        IReadOnlyCollection<Guid> mediaIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mediaIds);
        if (mediaIds.Count == 0)
        {
            return true;
        }

        var distinctMediaIds = mediaIds.Distinct().ToArray();
        var validMediaCount = await _db.Medias
            .Where(media => distinctMediaIds.Contains(media.Id) &&
                            (media.FileType.StartsWith("image/") || media.FileType.StartsWith("video/")))
            .CountAsync(cancellationToken);

        return validMediaCount == distinctMediaIds.Length;
    }

    public Task<ReturnRequest?> GetByIdWithDetailsAsync(
        Guid returnRequestId,
        CancellationToken cancellationToken = default)
    {
        return _db.ReturnRequests
            .AsSplitQuery()
            .Include(returnRequest => returnRequest.Items)
                .ThenInclude(item => item.OrderItem)
                    .ThenInclude(orderItem => orderItem.Product)
            .Include(returnRequest => returnRequest.Order)
                .ThenInclude(order => order.Addresses)
            .Include(returnRequest => returnRequest.Order)
                .ThenInclude(order => order.User)
            .FirstOrDefaultAsync(returnRequest => returnRequest.Id == returnRequestId, cancellationToken);
    }

    public Task<List<ReturnRequest>> GetByOrderIdWithDetailsAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        return _db.ReturnRequests
            .AsSplitQuery()
            .Where(returnRequest => returnRequest.OrderId == orderId)
            .Include(returnRequest => returnRequest.Items)
                .ThenInclude(item => item.OrderItem)
            .Include(returnRequest => returnRequest.Order)
                .ThenInclude(order => order.User)
            .OrderByDescending(returnRequest => returnRequest.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<ReturnShipment?> GetReturnShipmentByReturnNumberAsync(
        string returnNumber,
        CancellationToken cancellationToken = default)
    {
        return _db.ReturnShipments
            .Include(shipment => shipment.ReturnRequest)
            .FirstOrDefaultAsync(
                shipment => shipment.ReturnRequest.ReturnNumber == returnNumber,
                cancellationToken);
    }

    public Task<ReturnShipment?> GetReturnShipmentByShipmentIdAsync(
        long shipmentId,
        CancellationToken cancellationToken = default)
    {
        return _db.ReturnShipments
            .FirstOrDefaultAsync(shipment => shipment.ShipmentId == shipmentId, cancellationToken);
    }

    public Task<ReturnShipment?> GetReturnShipmentByReturnRequestIdAsync(
        Guid returnRequestId,
        CancellationToken cancellationToken = default)
    {
        return _db.ReturnShipments
            .Include(shipment => shipment.ReturnRequest)
                .ThenInclude(returnRequest => returnRequest.StatusHistories)
            .FirstOrDefaultAsync(shipment => shipment.ReturnRequestId == returnRequestId, cancellationToken);
    }

    public Task<ReturnShipment?> GetReturnShipmentByShiprocketOrderIdAsync(
        long shiprocketOrderId,
        CancellationToken cancellationToken = default)
    {
        return _db.ReturnShipments
            .Include(shipment => shipment.ReturnRequest)
            .FirstOrDefaultAsync(
                shipment => shipment.ShiprocketOrderId == shiprocketOrderId,
                cancellationToken);
    }

    public async Task UpdateReturnShipmentAsync(
        ReturnShipment returnShipment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(returnShipment);
        if (_db.Entry(returnShipment).State == EntityState.Detached)
        {
            _db.ReturnShipments.Update(returnShipment);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        ReturnRequest returnRequest,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(returnRequest);
        if (_db.Entry(returnRequest).State == EntityState.Detached)
        {
            _db.ReturnRequests.Update(returnRequest);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Dictionary<Guid, ReturnRequestStatus>> GetLatestActiveReturnRequestStatusesAsync(
        IReadOnlyCollection<Guid> orderIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(orderIds);
        if (orderIds.Count == 0)
        {
            return [];
        }

        var returnRequestStatuses = await _db.ReturnRequests
            .AsNoTracking()
            .Where(returnRequest => orderIds.Contains(returnRequest.OrderId) &&
                                    returnRequest.Status != ReturnRequestStatus.Rejected)
            .OrderByDescending(returnRequest => returnRequest.CreatedAt)
            .Select(returnRequest => new { returnRequest.OrderId, returnRequest.Status })
            .ToListAsync(cancellationToken);

        return returnRequestStatuses
            .GroupBy(returnRequest => returnRequest.OrderId)
            .ToDictionary(group => group.Key, group => group.First().Status);
    }

    public Task<ReturnRequestStatus?> GetLatestStatusByOrderIdAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        return _db.ReturnRequests
            .AsNoTracking()
            .Where(returnRequest => returnRequest.OrderId == orderId)
            .OrderByDescending(returnRequest => returnRequest.CreatedAt)
            .Select(returnRequest => (ReturnRequestStatus?)returnRequest.Status)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<ReturnRequest>> GetAllAsync(
        int pageNumber,
        int pageSize,
        ReturnRequestStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.ReturnRequests.AsNoTracking();
        if (status.HasValue)
        {
            query = query.Where(returnRequest => returnRequest.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .AsSplitQuery()
            .Include(returnRequest => returnRequest.Items)
                .ThenInclude(item => item.OrderItem)
            .Include(returnRequest => returnRequest.Order)
                .ThenInclude(order => order.User)
            .OrderByDescending(returnRequest => returnRequest.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ReturnRequest>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }
}
