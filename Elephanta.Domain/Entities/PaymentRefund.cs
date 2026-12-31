using Elephanta.Domain.Common;
using Elephanta.Domain.Enums;

namespace Elephanta.Domain.Entities;

public class PaymentRefund : BaseEntity
{
    public Guid PaymentId { get; set; }

    public Payment Payment { get; set; } = null!;

    public string? ProviderRefundId { get; set; }

    public long Amount { get; set; }

    public long? BaseAmount { get; set; }

    public string? Currency { get; set; }

    public string? Receipt { get; set; }

    public string? AcquirerArn { get; set; }

    public DateTimeOffset? ProviderCreatedAt { get; set; }

    public string? BatchId { get; set; }

    public PaymentRefundStatus Status { get; set; } = PaymentRefundStatus.Pending;

    public string? SpeedProcessed { get; set; }

    public string? SpeedRequested { get; set; }

    public string? Notes { get; set; }

    public string? FailureReason { get; set; }
}
