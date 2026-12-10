using System.ComponentModel;

namespace Elephanta.Domain.Enums;

public enum ShiprocketShipmentStatus
{
    [Description("Shipment record created and awaiting Shiprocket sync.")]
    Pending = 0,

    [Description("Courier AWB has been assigned to the shipment.")]
    AwbAssigned = 1,

    [Description("Shipping label has been generated.")]
    LabelGenerated = 2,

    [Description("Courier pickup has been scheduled.")]
    PickupScheduled = 3,

    [Description("Courier pickup is queued.")]
    PickupQueued = 4,

    [Description("Shipping manifest has been generated.")]
    ManifestGenerated = 5,

    [Description("Shipment has been dispatched and is in transit.")]
    Shipped = 6,

    [Description("Shipment has been delivered to the customer.")]
    Delivered = 7,

    [Description("Shipment has been cancelled.")]
    Cancelled = 8,

    [Description("Return to Origin (RTO) has been initiated.")]
    RtoInitiated = 9,

    [Description("Returned shipment has been delivered back to the seller.")]
    RtoDelivered = 10,

    [Description("Shipment has been marked as lost by the courier.")]
    Lost = 12,

    [Description("An error occurred while scheduling courier pickup.")]
    PickupError = 13,

    [Description("Return to Origin (RTO) has been acknowledged by the courier.")]
    RtoAcknowledged = 14,

    [Description("Courier pickup has been rescheduled.")]
    PickupRescheduled = 15,

    [Description("Shipment has been requested for cancellation by customer or admin.")]
    CancellationRequested = 16,

    [Description("Shipment is out for delivery to the customer.")]
    OutForDelivery = 17,

    [Description("Shipment is in transit between courier hubs.")]
    InTransit = 18,

    [Description("Courier rider is out for pickup from the warehouse.")]
    OutForPickup = 19,

    [Description("Pickup failed due to an operational exception.")]
    PickupException = 20,

    [Description("Delivery attempt failed (Non-Delivery Report).")]
    Undelivered = 21,

    [Description("Shipment is delayed in transit.")]
    Delayed = 22,

    [Description("Shipment was partially delivered.")]
    PartialDelivered = 23,

    [Description("Shipment was destroyed in transit.")]
    Destroyed = 24,

    [Description("Shipment was damaged in transit.")]
    Damaged = 25,

    [Description("Shipment has been fulfilled.")]
    Fulfilled = 26,

    [Description("Shipment has reached the destination city hub.")]
    ReachedAtDestinationHub = 38,

    [Description("Shipment has been picked up by the courier rider.")]
    PickedUp = 42
}
