using Elephanta.Domain.Common;
using Elephanta.Domain.Enums;

namespace Elephanta.Domain.Entities;

public class Payment : BaseEntity
{
    public Guid OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public string Provider { get; set; } = null!;

    public PaymentMethod PaymentMethod { get; set; }

    public string? ProviderReference { get; set; }

    public string? ProviderOrderId { get; set; }

    public string? ProviderSignature { get; set; }

    public decimal Amount { get; set; }

    public string? Currency { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public DateTime? PaidAt { get; set; }

    public string? FailureReason { get; set; }

    public ICollection<PaymentRefund> Refunds { get; set; } = new List<PaymentRefund>();
}
