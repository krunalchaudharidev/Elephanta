using Elephanta.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Elephanta.Infrastructure.Persistence.Configurations;

public class ReturnRequestItemConfiguration : IEntityTypeConfiguration<ReturnRequestItem>
{
    public void Configure(EntityTypeBuilder<ReturnRequestItem> builder)
    {
        builder.ToTable("ReturnRequestItems", table => table.HasCheckConstraint(
            "CK_ReturnRequestItems_Quantity_Positive",
            "\"Quantity\" > 0"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Quantity).IsRequired();
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(500);
        builder.Property(x => x.CustomerComments).HasMaxLength(2000);
        builder.Property(x => x.ProofMediaUrls).IsRequired().HasColumnType("jsonb");
        builder.Property(x => x.ItemStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);
        builder.Property(x => x.RefundAmount).HasColumnType("decimal(18,4)");
        builder.Property(x => x.RejectionOrQcReason).HasMaxLength(1000);

        builder.HasIndex(x => x.ReturnRequestId);
        builder.HasIndex(x => x.OrderItemId);

        builder.HasOne(x => x.ReturnRequest)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.ReturnRequestId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        builder.HasOne(x => x.OrderItem)
            .WithMany(x => x.ReturnRequestItems)
            .HasForeignKey(x => x.OrderItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}
