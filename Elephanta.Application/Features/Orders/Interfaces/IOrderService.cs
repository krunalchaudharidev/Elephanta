using Elephanta.Application.Features.Orders.DTOs;
using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;
using Elephanta.Application.Common;

namespace Elephanta.Application.Features.Orders.Interfaces;

public interface IOrderService
{
    Task<OrderDetailsResponse?> GetMyOrderAsync(Guid userId, Guid orderId);

    Task<(bool IsValidFilter, List<MyOrderSummaryResponse> Orders)> GetMyOrdersAsync(
        Guid userId,
        string filter,
        CancellationToken cancellationToken = default);

    Task<(bool IsValidRequest, PagedResult<AdminOrderSummaryResponse> Orders)> GetOrdersForAdminAsync(
        int pageNumber,
        int pageSize,
        string filter,
        CancellationToken cancellationToken = default);

    Task<AdminOrderDetailsResponse?> GetOrderDetailsForAdminAsync(Guid orderId);

    Task<PagedResult<ReturnRequestListResponse>> GetReturnRequestsAsync(
        int pageNumber,
        int pageSize,
        ReturnRequestStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<(AcceptReturnRequestResponse? Response, string? Error, bool IsNotFound, bool IsConflict)> AcceptReturnRequestAsync(
        Guid returnRequestId,
        Guid? changedByUserId,
        CancellationToken cancellationToken = default);

    Task<(RejectReturnRequestResponse? Response, string? Error, bool IsNotFound, bool IsConflict)> RejectReturnRequestAsync(
        Guid returnRequestId,
        RejectReturnRequest request,
        Guid? changedByUserId,
        CancellationToken cancellationToken = default);

    Task<(ShiprocketOrderCreatedResponse? Response, string? Error, bool IsNotFound, bool IsConflict)> CreateShiprocketOrderAsync(
        Guid orderId,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<(long? ShipmentId, string? Error, bool IsNotFound, bool IsConflict)> ReadyToShipAsync(
        Guid orderId,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<(long? ShipmentId, string? Error, bool IsNotFound, bool IsConflict)> ReadyToShipReturnAsync(
        Guid returnRequestId,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<(OrderTrackingResponse? Response, string? Error, bool IsBadRequest)> GetByOrderNumberAsync(
        string orderNumber,
        string? phoneNumber,
        string? email,
        CancellationToken cancellationToken = default);

    Task<(ReturnRequest? ReturnRequest, string? Error, bool IsConflict)> CreateReturnRequestAsync(
        Guid orderId,
        Guid? userId,
        CreateReturnRequest request,
        CancellationToken cancellationToken = default);

    Task<PlaceOrderResponse> PlaceOrderAsync(
        Guid? userId,
        string? sessionId,
        PlaceOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> CancelOrderLocallyAsync(Guid orderId, Guid? changedByUserId);

    Task<bool> ConfirmPrepaidPaymentAsync(
        string razorpayOrderId,
        string razorpayPaymentId,
        string? razorpaySignature = null,
        CancellationToken cancellationToken = default);

    Task<decimal> GetShippingChargesAsync(
        IReadOnlyCollection<CartItem> cartItems,
        decimal subtotal,
        decimal discountAmount,
        string deliveryPostalCode,
        string paymentMethod,
        CancellationToken cancellationToken = default);
}
