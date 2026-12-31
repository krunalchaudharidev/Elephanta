namespace Elephanta.Application.Features.Orders.DTOs;

public sealed class ReturnRequestListResponse
{
    public Guid Id { get; set; }

    public string ReturnNumber { get; set; } = string.Empty;

    public Guid OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string? CustomerEmail { get; set; }

    public string? CustomerPhoneNumber { get; set; }

    public string Status { get; set; } = string.Empty;

    public decimal TotalRefundAmount { get; set; }

    public string RefundMethod { get; set; } = string.Empty;

    public string? CustomerUpiId { get; set; }

    public string? ShiprocketReturnOrderId { get; set; }

    public string? ShiprocketReverseAwb { get; set; }

    public string? RazorpayRefundId { get; set; }

    public string? AdminNotes { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<ReturnRequestListItemResponse> Items { get; set; } = [];
}

public sealed class ReturnRequestListItemResponse
{
    public Guid Id { get; set; }

    public Guid OrderItemId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string ProductSku { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public string Reason { get; set; } = string.Empty;

    public string? CustomerComments { get; set; }

    public string ProofMediaIds { get; set; } = "[]";

    public string ItemStatus { get; set; } = string.Empty;

    public decimal RefundAmount { get; set; }

    public string? RejectionOrQcReason { get; set; }
}
