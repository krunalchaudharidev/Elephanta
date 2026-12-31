namespace Elephanta.Application.Features.Orders.DTOs;

public sealed class ShiprocketOrderCreatedResponse
{
    public Guid OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public long? ShipmentId { get; set; }
}
