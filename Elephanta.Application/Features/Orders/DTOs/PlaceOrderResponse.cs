namespace Elephanta.Application.Features.Orders.DTOs;

public sealed class PlaceOrderResponse
{
    public Guid OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string? RazorPaymentOrderId { get; set; }
}
