using Elephanta.Domain.Common;
using Elephanta.Domain.Enums;

namespace Elephanta.Domain.Entities;

public class ReturnRequest : BaseEntity
{
    public string ReturnNumber { get; set; } = null!;

    public Guid OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public ReturnRequestStatus Status { get; set; } = ReturnRequestStatus.Requested;

    public decimal TotalRefundAmount { get; set; }

    public RefundMethod RefundMethod { get; set; }

    public string? CustomerUpiId { get; set; }

    public string? ShiprocketReturnOrderId { get; set; }

    public string? ShiprocketReverseAwb { get; set; }

    public string? RazorpayRefundId { get; set; }

    public string? AdminNotes { get; set; }

    public ICollection<ReturnRequestItem> Items { get; set; } = new List<ReturnRequestItem>();

    public ICollection<ReturnShipment> ReturnShipments { get; set; } = new List<ReturnShipment>();

    public ICollection<ReturnStatusHistory> StatusHistories { get; set; } = new List<ReturnStatusHistory>();
}
