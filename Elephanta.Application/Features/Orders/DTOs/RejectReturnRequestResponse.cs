namespace Elephanta.Application.Features.Orders.DTOs;

public sealed class RejectReturnRequestResponse
{
    public Guid Id { get; set; }

    public string ReturnNumber { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;
}
