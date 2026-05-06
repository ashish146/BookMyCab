using BookMyCab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookMyCab.Infrastructure.Configurations;

public class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Code).IsRequired().HasMaxLength(30);
        builder.HasIndex(c => c.Code).IsUnique();
        builder.Property(c => c.Description).HasMaxLength(200);
        builder.Property(c => c.DiscountValue).HasColumnType("decimal(10,2)");
        builder.Property(c => c.MaxDiscountAmount).HasColumnType("decimal(10,2)");
        builder.Property(c => c.MinOrderAmount).HasColumnType("decimal(10,2)");
    }
}
