using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;
using Elephanta.Application.Common;

namespace Elephanta.Application.Features.Orders.Interfaces;

public interface IReturnRequestRepository
{
    Task<Order?> GetOrderForReturnAsync(
        Guid orderId,
        Guid? userId,
        string? guestEmail,
        string? guestPhoneNumber,
        CancellationToken cancellationToken = default);

    Task<bool> TryAddAsync(
        ReturnRequest returnRequest,
        CancellationToken cancellationToken = default);

    Task<bool> AreProofMediaIdsValidAsync(
        IReadOnlyCollection<Guid> mediaIds,
        CancellationToken cancellationToken = default);

    Task<ReturnRequest?> GetByIdWithDetailsAsync(
        Guid returnRequestId,
        CancellationToken cancellationToken = default);

    Task<List<ReturnRequest>> GetByOrderIdWithDetailsAsync(
        Guid orderId,
        CancellationToken cancellationToken = default);

    Task<ReturnShipment?> GetReturnShipmentByReturnNumberAsync(
        string returnNumber,
        CancellationToken cancellationToken = default);

    Task<ReturnShipment?> GetReturnShipmentByShiprocketOrderIdAsync(
        long shiprocketOrderId,
        CancellationToken cancellationToken = default);

    Task<ReturnShipment?> GetReturnShipmentByShipmentIdAsync(
        long shipmentId,
        CancellationToken cancellationToken = default);

    Task<ReturnShipment?> GetReturnShipmentByReturnRequestIdAsync(
        Guid returnRequestId,
        CancellationToken cancellationToken = default);

    Task UpdateReturnShipmentAsync(
        ReturnShipment returnShipment,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        ReturnRequest returnRequest,
        CancellationToken cancellationToken = default);

    Task<Dictionary<Guid, ReturnRequestStatus>> GetLatestActiveReturnRequestStatusesAsync(
        IReadOnlyCollection<Guid> orderIds,
        CancellationToken cancellationToken = default);

    Task<ReturnRequestStatus?> GetLatestStatusByOrderIdAsync(
        Guid orderId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ReturnRequest>> GetAllAsync(
        int pageNumber,
        int pageSize,
        ReturnRequestStatus? status = null,
        CancellationToken cancellationToken = default);
}
