using BookMyCab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookMyCab.Infrastructure.Configurations;

public class TourPackageConfiguration : IEntityTypeConfiguration<TourPackage>
{
    public void Configure(EntityTypeBuilder<TourPackage> builder)
    {
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Name).IsRequired().HasMaxLength(150);
        builder.Property(t => t.ShortDescription).IsRequired().HasMaxLength(300);
        builder.Property(t => t.Description).HasMaxLength(2000);
        builder.Property(t => t.Highlights).HasMaxLength(1000);
        builder.Property(t => t.CoveredPlaces).HasMaxLength(500);
        builder.Property(t => t.BasePrice).HasColumnType("decimal(10,2)");
        builder.Property(t => t.ImageUrl).HasMaxLength(500);
        builder.Property(t => t.IconClass).HasMaxLength(100);
    }
}
