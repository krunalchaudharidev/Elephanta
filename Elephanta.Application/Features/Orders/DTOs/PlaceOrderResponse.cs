namespace Elephanta.Application.Features.Orders.DTOs;

public sealed class PlaceOrderResponse
{
    public Guid OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string? RazorPaymentOrderId { get; set; }

    public string? RazorpayKeyId { get; set; }

    public long? AmountInPaise { get; set; }

    public string Currency { get; set; } = "INR";
}
