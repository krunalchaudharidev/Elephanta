using Elephanta.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Elephanta.Infrastructure.Persistence.Configurations;

public class ReturnStatusHistoryConfiguration : IEntityTypeConfiguration<ReturnStatusHistory>
{
    public void Configure(EntityTypeBuilder<ReturnStatusHistory> builder)
    {
        builder.ToTable("ReturnStatusHistories");

        builder.HasKey(history => history.Id);

        builder.Property(history => history.PreviousStatus).HasMaxLength(50);
        builder.Property(history => history.NewStatus)
            .IsRequired()
            .HasMaxLength(50);
        builder.Property(history => history.Note).HasMaxLength(1000);

        builder.HasIndex(history => new { history.ReturnRequestId, history.CreatedAt });
        builder.HasIndex(history => history.ChangedByUserId);

        builder.HasOne(history => history.ReturnRequest)
            .WithMany(returnRequest => returnRequest.StatusHistories)
            .HasForeignKey(history => history.ReturnRequestId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(history => history.ChangedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
