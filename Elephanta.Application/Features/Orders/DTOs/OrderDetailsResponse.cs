namespace Elephanta.Application.Features.Orders.DTOs;

public class AdminOrderSummaryResponse
{
    public Guid Id { get; set; }

    public Guid? UserId { get; set; }

    public string? UserName { get; set; }

    public string? UserEmail { get; set; }

    public string? UserPhone { get; set; }

    public string? GuestEmail { get; set; }

    public string? GuestPhoneNumber { get; set; }

    public string? GuestName { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public decimal Subtotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal ShippingAmount { get; set; }

    public decimal ShippingCost { get; set; }

    public decimal TotalAmount { get; set; }

    public string? Currency { get; set; }

    public DateTime CreatedAt { get; set; }
}

public sealed class AdminOrderDetailsResponse : AdminOrderSummaryResponse
{
    public List<OrderItemDetailsResponse> Items { get; set; } = [];

    public List<OrderAddressDetailsResponse> Addresses { get; set; } = [];

    public List<OrderStatusHistoryDetailsResponse> StatusHistory { get; set; } = [];

    public List<OrderShipmentDetailsResponse> Shipments { get; set; } = [];

    public List<OrderPaymentDetailsResponse> Payments { get; set; } = [];

    public List<OrderOfferUsageDetailsResponse> OfferUsages { get; set; } = [];
}

public sealed class MyOrderSummaryResponse
{
    public Guid Id { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public bool HasReturnRequest { get; set; }

    public string? ReturnRequestStatus { get; set; }

    public decimal Subtotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal ShippingAmount { get; set; }

    public decimal TotalAmount { get; set; }

    public string? Currency { get; set; }

    public DateTime CreatedAt { get; set; }
}

public sealed class OrderDetailsResponse
{
    public Guid Id { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public decimal Subtotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal ShippingAmount { get; set; }

    public decimal TotalAmount { get; set; }

    public string? Currency { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<OrderItemDetailsResponse> Items { get; set; } = [];

    public List<OrderAddressDetailsResponse> Addresses { get; set; } = [];

    public List<OrderPaymentDetailsResponse> Payments { get; set; } = [];

    public List<OrderStatusHistoryDetailsResponse> StatusHistory { get; set; } = [];

    public List<OrderOfferUsageDetailsResponse> OfferUsages { get; set; } = [];

    public List<ReturnRequestListResponse> ReturnRequests { get; set; } = [];
}

public sealed class OrderItemDetailsResponse
{
    public Guid OrderItemId { get; set; }

    public Guid? ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string ProductSku { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal LineTotal { get; set; }
}

public sealed class OrderAddressDetailsResponse
{
    public string AddressType { get; set; } = string.Empty;

    public string RecipientName { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public string AddressLine1 { get; set; } = string.Empty;

    public string? AddressLine2 { get; set; }

    public string City { get; set; } = string.Empty;

    public string? State { get; set; }

    public string PostalCode { get; set; } = string.Empty;

    public string Country { get; set; } = string.Empty;
}

public sealed class OrderPaymentDetailsResponse
{
    public string PaymentMethod { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string? Currency { get; set; }

    public DateTime? PaidAt { get; set; }
}

public sealed class OrderStatusHistoryDetailsResponse
{
    public string? PreviousStatus { get; set; }

    public string NewStatus { get; set; } = string.Empty;

    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }
}

public sealed class OrderShipmentDetailsResponse
{
    public long? ShiprocketOrderId { get; set; }

    public long? ShipmentId { get; set; }

    public string? AwbCode { get; set; }

    public int? CourierCompanyId { get; set; }

    public string? CourierName { get; set; }

    public string? PickupLocation { get; set; }

    public decimal WeightKg { get; set; }

    public decimal LengthCm { get; set; }

    public decimal BreadthCm { get; set; }

    public decimal HeightCm { get; set; }

    public string ShipmentStatus { get; set; } = string.Empty;

    public bool IsPickupScheduled { get; set; }

    public DateTimeOffset? PickupScheduledDate { get; set; }

    public DateTimeOffset? EstimatedDeliveryDate { get; set; }

    public DateTimeOffset? DeliveredAt { get; set; }

    public string? LabelUrl { get; set; }

    public string? InvoiceUrl { get; set; }

    public string? ManifestUrl { get; set; }

    public string? TrackingUrl { get; set; }

    public string? Note { get; set; }
}

public sealed class OrderOfferUsageDetailsResponse
{
    public Guid Id { get; set; }

    public Guid OfferId { get; set; }

    public string? OfferName { get; set; }

    public string? OfferCode { get; set; }

    public Guid? UserId { get; set; }

    public string? GuestEmail { get; set; }

    public string? GuestPhoneNumber { get; set; }

    public decimal DiscountAmount { get; set; }

    public DateTime UsedAt { get; set; }
}
