using Elephanta.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Elephanta.Infrastructure.Persistence.Configurations;

public class PaymentRefundConfiguration : IEntityTypeConfiguration<PaymentRefund>
{
    public void Configure(EntityTypeBuilder<PaymentRefund> builder)
    {
        builder.ToTable("PaymentRefunds");

        builder.HasKey(refund => refund.Id);

        builder.Property(refund => refund.ProviderRefundId).HasMaxLength(100);
        builder.Property(refund => refund.Amount).HasColumnType("bigint");
        builder.Property(refund => refund.BaseAmount).HasColumnType("bigint");
        builder.Property(refund => refund.Currency).HasMaxLength(3);
        builder.Property(refund => refund.Receipt).HasMaxLength(100);
        builder.Property(refund => refund.AcquirerArn).HasMaxLength(200);
        builder.Property(refund => refund.BatchId).HasMaxLength(100);
        builder.Property(refund => refund.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);
        builder.Property(refund => refund.SpeedProcessed).HasMaxLength(50);
        builder.Property(refund => refund.SpeedRequested).HasMaxLength(50);
        builder.Property(refund => refund.Notes).HasColumnType("jsonb");
        builder.Property(refund => refund.FailureReason).HasMaxLength(1000);

        builder.HasIndex(refund => refund.PaymentId);
        builder.HasIndex(refund => refund.ProviderRefundId).IsUnique();

        builder.HasOne(refund => refund.Payment)
            .WithMany(payment => payment.Refunds)
            .HasForeignKey(refund => refund.PaymentId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
