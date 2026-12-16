using Elephanta.Application.Features.Orders.DTOs;
using Elephanta.Domain.Entities;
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
