using Elephanta.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Elephanta.Infrastructure.Persistence.Configurations;

public class OrderShipmentConfiguration : IEntityTypeConfiguration<OrderShipment>
{
    public void Configure(EntityTypeBuilder<OrderShipment> builder)
    {
        builder.ToTable("OrderShipments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.AwbCode).HasMaxLength(100);
        builder.Property(x => x.CourierName).HasMaxLength(200);
        builder.Property(x => x.PickupLocation).HasMaxLength(200);
        builder.Property(x => x.ShipmentStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.WeightKg).HasColumnType("decimal(18,3)");
        builder.Property(x => x.LengthCm).HasColumnType("decimal(18,2)");
        builder.Property(x => x.BreadthCm).HasColumnType("decimal(18,2)");
        builder.Property(x => x.HeightCm).HasColumnType("decimal(18,2)");
        builder.Property(x => x.Note).HasMaxLength(1000);
        builder.Property(x => x.LastWebhookPayload).HasColumnType("text");

        builder.HasIndex(x => x.OrderId);
        builder.HasIndex(x => x.ShiprocketOrderId);
        builder.HasIndex(x => x.ShipmentId);
        builder.HasIndex(x => x.AwbCode);

        builder.HasOne(x => x.Order)
            .WithMany(x => x.OrderShipments)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
