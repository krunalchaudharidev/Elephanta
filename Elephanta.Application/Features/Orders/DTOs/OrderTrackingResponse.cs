namespace Elephanta.Application.Features.Orders.DTOs;

public sealed class OrderTrackingResponse
{
    public string OrderNumber { get; set; } = string.Empty;

    public DateTime OrderCreatedAt { get; set; }

    public string? PaymentMethod { get; set; }

    public string? CustomerName { get; set; }

    public string? CustomerEmail { get; set; }

    public string? CustomerPhoneNumber { get; set; }

    public string? OrderStatus { get; set; }

    public string? ReturnRequestStatus { get; set; }

    public string? ShipmentStatus { get; set; }

    public string? EstimatedDelivery { get; set; }

    public string? Carrier { get; set; }

    public string? LastUpdateLocation { get; set; }

    public List<OrderItemDetailsResponse> Items { get; set; } = [];

    public List<OrderTrackingHistoryItem> TrackingHistory { get; set; } = [];
}

public sealed class OrderTrackingHistoryItem
{
    public string? Title { get; set; }

    public string? Description { get; set; }

    public string? Timestamp { get; set; }

    public bool Completed { get; set; }
}
