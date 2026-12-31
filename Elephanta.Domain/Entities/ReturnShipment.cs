using Elephanta.Domain.Common;
using Elephanta.Domain.Enums;

namespace Elephanta.Domain.Entities;

public class ReturnShipment : BaseEntity
{
    public Guid ReturnRequestId { get; set; }

    public long? ShiprocketOrderId { get; set; }

    public long? ShipmentId { get; set; }

    public string? AwbCode { get; set; }

    public int? CourierCompanyId { get; set; }

    public string? CourierName { get; set; }

    public string? PickupLocation { get; set; }

    public decimal WeightKg { get; set; } = 0.500m;

    public decimal LengthCm { get; set; } = 10.00m;

    public decimal BreadthCm { get; set; } = 10.00m;

    public decimal HeightCm { get; set; } = 10.00m;

    public ShiprocketShipmentStatus ShipmentStatus { get; set; } = ShiprocketShipmentStatus.PickupQueued;

    public bool IsPickupScheduled { get; set; }

    public DateTimeOffset? PickupScheduledDate { get; set; }

    public DateTimeOffset? EstimatedDeliveryDate { get; set; }

    public DateTimeOffset? DeliveredAt { get; set; }

    public string? LabelUrl { get; set; }

    public string? InvoiceUrl { get; set; }

    public string? ManifestUrl { get; set; }

    public string? TrackingUrl { get; set; }

    public string? Note { get; set; }

    public string? LastWebhookPayload { get; set; }

    public ReturnRequest ReturnRequest { get; set; } = null!;
}
