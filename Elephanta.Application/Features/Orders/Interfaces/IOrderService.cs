using Elephanta.Application.Features.Orders.DTOs;
using Elephanta.Domain.Entities;

namespace Elephanta.Application.Features.Orders.Interfaces;

public interface IOrderService
{
    Task<PlaceOrderResponse> PlaceOrderAsync(
        Guid? userId,
        string? sessionId,
        PlaceOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> CancelOrderLocallyAsync(Guid orderId, Guid? changedByUserId);

    Task<decimal> GetShippingChargesAsync(
        IReadOnlyCollection<CartItem> cartItems,
        decimal subtotal,
        decimal discountAmount,
        string deliveryPostalCode,
        string paymentMethod,
        CancellationToken cancellationToken = default);
}
