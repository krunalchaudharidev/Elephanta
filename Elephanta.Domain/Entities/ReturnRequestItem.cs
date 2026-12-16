using Elephanta.Domain.Common;
using Elephanta.Domain.Enums;

namespace Elephanta.Domain.Entities;

public class ReturnRequestItem : BaseEntity
{
    public Guid ReturnRequestId { get; set; }

    public ReturnRequest ReturnRequest { get; set; } = null!;

    public Guid OrderItemId { get; set; }

    public OrderItem OrderItem { get; set; } = null!;

    public int Quantity { get; set; }

    public string Reason { get; set; } = null!;

    public string? CustomerComments { get; set; }

    public string ProofMediaUrls { get; set; } = "[]";

    public ReturnRequestItemStatus ItemStatus { get; set; } = ReturnRequestItemStatus.Pending;

    public decimal RefundAmount { get; set; }

    public string? RejectionOrQcReason { get; set; }
}
