namespace Elephanta.Application.Features.Orders.DTOs;

public sealed class AcceptReturnRequestResponse
{
    public Guid ReturnRequestId { get; set; }

    public string ReturnNumber { get; set; } = string.Empty;

    public long ShiprocketOrderId { get; set; }

    public long? ShiprocketShipmentId { get; set; }

    public string? AwbCode { get; set; }

    public int CourierCompanyId { get; set; }

    public string CourierName { get; set; } = string.Empty;

    public string? Status { get; set; }
}
