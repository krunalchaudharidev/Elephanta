using Elephanta.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Elephanta.Infrastructure.Persistence.Configurations;

public class ReturnShipmentConfiguration : IEntityTypeConfiguration<ReturnShipment>
{
    public void Configure(EntityTypeBuilder<ReturnShipment> builder)
    {
        builder.ToTable("ReturnShipments");

        builder.HasKey(shipment => shipment.Id);

        builder.Property(shipment => shipment.AwbCode).HasMaxLength(100);
        builder.Property(shipment => shipment.CourierName).HasMaxLength(200);
        builder.Property(shipment => shipment.PickupLocation).HasMaxLength(200);
        builder.Property(shipment => shipment.ShipmentStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(shipment => shipment.WeightKg).HasColumnType("decimal(18,3)");
        builder.Property(shipment => shipment.LengthCm).HasColumnType("decimal(18,2)");
        builder.Property(shipment => shipment.BreadthCm).HasColumnType("decimal(18,2)");
        builder.Property(shipment => shipment.HeightCm).HasColumnType("decimal(18,2)");
        builder.Property(shipment => shipment.Note).HasMaxLength(1000);
        builder.Property(shipment => shipment.LastWebhookPayload).HasColumnType("text");

        builder.HasIndex(shipment => shipment.ReturnRequestId);
        builder.HasIndex(shipment => shipment.ShiprocketOrderId);
        builder.HasIndex(shipment => shipment.ShipmentId);
        builder.HasIndex(shipment => shipment.AwbCode);

        builder.HasOne(shipment => shipment.ReturnRequest)
            .WithMany(returnRequest => returnRequest.ReturnShipments)
            .HasForeignKey(shipment => shipment.ReturnRequestId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
