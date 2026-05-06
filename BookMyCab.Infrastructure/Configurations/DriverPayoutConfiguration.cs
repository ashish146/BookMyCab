using BookMyCab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookMyCab.Infrastructure.Configurations;

public class DriverPayoutConfiguration : IEntityTypeConfiguration<DriverPayout>
{
    public void Configure(EntityTypeBuilder<DriverPayout> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Amount).HasColumnType("decimal(12,2)");
        builder.Property(p => p.Status).HasConversion<string>();
        builder.Property(p => p.PaymentMethod).HasMaxLength(50);
        builder.Property(p => p.TransactionReference).HasMaxLength(200);
        builder.Property(p => p.Notes).HasMaxLength(500);

        builder.HasOne(p => p.Driver)
            .WithMany()
            .HasForeignKey(p => p.DriverId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
