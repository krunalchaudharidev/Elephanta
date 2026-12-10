using System.ComponentModel;

namespace Elephanta.Domain.Enums;

public enum OrderStatus
{
    [Description("Order placed successfully and awaiting confirmation.")]
    Pending = 0,

    [Description("Order has been confirmed by the admin.")]
    Confirmed = 1,

    [Description("Order is being prepared for shipment.")]
    Processing = 2,

    [Description("Order has been packed and is ready for courier pickup.")]
    ReadyToShip = 3,

    [Description("Order has been handed over to the courier.")]
    Shipped = 4,

    [Description("Order is out for delivery to the customer.")]
    OutForDelivery = 5,

    [Description("Order has been successfully delivered.")]
    Delivered = 6,

    [Description("Order has been cancelled.")]
    Cancelled = 7,

    [Description("Order has been rejected by the admin.")]
    Rejected = 8,

    [Description("Returned order has been received by the seller.")]
    Returned = 9,

    [Description("Refund has been successfully processed.")]
    Refunded = 10
}
