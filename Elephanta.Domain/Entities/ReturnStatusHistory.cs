using Elephanta.Domain.Common;

namespace Elephanta.Domain.Entities;

public class ReturnStatusHistory : BaseEntity
{
    public Guid ReturnRequestId { get; set; }

    public ReturnRequest ReturnRequest { get; set; } = null!;

    public string? PreviousStatus { get; set; }

    public string NewStatus { get; set; } = null!;

    public string? Note { get; set; }

    public Guid? ChangedByUserId { get; set; }
}
