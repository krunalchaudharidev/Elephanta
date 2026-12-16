using Elephanta.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Elephanta.Infrastructure.Persistence.Configurations;

public class ReturnRequestConfiguration : IEntityTypeConfiguration<ReturnRequest>
{
    public void Configure(EntityTypeBuilder<ReturnRequest> builder)
    {
        builder.ToTable("ReturnRequests");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ReturnNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(x => x.ReturnNumber).IsUnique();
        builder.HasIndex(x => x.OrderId);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.RefundMethod)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.TotalRefundAmount).HasColumnType("decimal(18,4)");
        builder.Property(x => x.CustomerUpiId).HasMaxLength(200);
        builder.Property(x => x.ShiprocketReturnOrderId).HasMaxLength(100);
        builder.Property(x => x.ShiprocketReverseAwb).HasMaxLength(100);
        builder.Property(x => x.RazorpayRefundId).HasMaxLength(100);
        builder.Property(x => x.AdminNotes).HasMaxLength(2000);

        builder.HasOne(x => x.Order)
            .WithMany(x => x.ReturnRequests)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}
