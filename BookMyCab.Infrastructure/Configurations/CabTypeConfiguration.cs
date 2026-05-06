using BookMyCab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookMyCab.Infrastructure.Configurations;

public class CabTypeConfiguration : IEntityTypeConfiguration<CabType>
{
    public void Configure(EntityTypeBuilder<CabType> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).IsRequired().HasMaxLength(50);
        builder.Property(c => c.Description).HasMaxLength(200);
        builder.Property(c => c.BaseFare).HasColumnType("decimal(10,2)");
        builder.Property(c => c.PerKmRate).HasColumnType("decimal(10,2)");
        builder.Property(c => c.PerMinuteRate).HasColumnType("decimal(10,2)");
        builder.Property(c => c.MinimumFare).HasColumnType("decimal(10,2)");
        builder.Property(c => c.NightSurchargePercent).HasColumnType("decimal(5,2)");
        builder.Property(c => c.WaitingChargePerMinute).HasColumnType("decimal(8,2)");
    }
}
