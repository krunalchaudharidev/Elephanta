namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class CourierServiceabilityRequest
{
    public int? PickupPostcode { get; set; }
    public int? DeliveryPostcode { get; set; }
    public int? OrderId { get; set; }
    public bool? Cod { get; set; }
    public string? Weight { get; set; }
    public int? Length { get; set; }
    public int? Breadth { get; set; }
    public int? Height { get; set; }
    public int? DeclaredValue { get; set; }
    public string? Mode { get; set; }
    public int? IsReturn { get; set; }
    public int? CouriersType { get; set; }
    public int? OnlyLocal { get; set; }
    public int? QcCheck { get; set; }
}
