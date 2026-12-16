using Elephanta.Domain.Common;
using Elephanta.Domain.Enums;

namespace Elephanta.Domain.Entities;

public class Order : BaseEntity
{
    public string OrderNumber { get; set; } = null!;

    public Guid? UserId { get; set; }

    public User? User { get; set; }

    public string? GuestEmail { get; set; }

    public string? GuestPhoneNumber { get; set; }

    public Guid? CartId { get; set; }

    public Guid? OfferId { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal Subtotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal ShippingAmount { get; set; }  // Amount charged to customer

    public decimal ShippingCost { get; set; } // Amount charged by Shiprocket

    public decimal TotalAmount { get; set; }

    public string? Currency { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    public ICollection<OrderAddress> Addresses { get; set; } = new List<OrderAddress>();

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public ICollection<OrderShipment> OrderShipments { get; set; } = new List<OrderShipment>();

    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = new List<OrderStatusHistory>();

    public ICollection<ReturnRequest> ReturnRequests { get; set; } = new List<ReturnRequest>();
}
