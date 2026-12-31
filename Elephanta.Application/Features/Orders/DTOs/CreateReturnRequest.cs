namespace Elephanta.Application.Features.Orders.DTOs;

public sealed class CreateReturnRequest
{
    public string? GuestEmail { get; set; }

    public string? GuestPhoneNumber { get; set; }

    public string? CustomerUpiId { get; set; }

    public List<CreateReturnRequestItem> Items { get; set; } = [];
}

public sealed class CreateReturnRequestItem
{
    public Guid OrderItemId { get; set; }

    public int Quantity { get; set; }

    public string Reason { get; set; } = null!;

    public string? CustomerComments { get; set; }

    public List<Guid> ProofMediaIds { get; set; } = [];
}
