using Elephanta.Application.Features.Orders.DTOs;

namespace Elephanta.Application.Features.Orders.Interfaces;

public interface IOrderService
{
    Task<PlaceOrderResponse> PlaceOrderAsync(
        Guid? userId,
        string? sessionId,
        PlaceOrderRequest request,
        CancellationToken cancellationToken = default);
}
