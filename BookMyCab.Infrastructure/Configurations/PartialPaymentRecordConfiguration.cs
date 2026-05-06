using BookMyCab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookMyCab.Infrastructure.Configurations;

public class PartialPaymentRecordConfiguration : IEntityTypeConfiguration<PartialPaymentRecord>
{
    public void Configure(EntityTypeBuilder<PartialPaymentRecord> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Amount).HasColumnType("decimal(10,2)");
        builder.Property(r => r.RemainingAmount).HasColumnType("decimal(10,2)");
        builder.Property(r => r.Method).HasConversion<string>();
        builder.Property(r => r.TransactionReference).HasMaxLength(100);

        builder.HasOne(r => r.Payment)
            .WithMany(p => p.PartialPaymentRecords)
            .HasForeignKey(r => r.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
