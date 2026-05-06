using BookMyCab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookMyCab.Infrastructure.Configurations;

public class RentalPackageConfiguration : IEntityTypeConfiguration<RentalPackage>
{
    public void Configure(EntityTypeBuilder<RentalPackage> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).IsRequired().HasMaxLength(100);
        builder.Property(r => r.PackageType).HasConversion<string>();
        builder.Property(r => r.Price).HasColumnType("decimal(10,2)");
        builder.Property(r => r.ExtraKmRate).HasColumnType("decimal(10,2)");
        builder.Property(r => r.ExtraHourRate).HasColumnType("decimal(10,2)");
    }
}
