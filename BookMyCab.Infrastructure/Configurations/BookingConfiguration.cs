using BookMyCab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookMyCab.Infrastructure.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.BookingNumber).IsRequired().HasMaxLength(20);
        builder.HasIndex(b => b.BookingNumber).IsUnique();
        builder.Property(b => b.Status).HasConversion<string>();
        builder.Property(b => b.BookingType).HasConversion<string>();
        builder.Property(b => b.PickupAddress).IsRequired().HasMaxLength(300);
        builder.Property(b => b.DropAddress).HasMaxLength(300);
        builder.Property(b => b.PassengerName).HasMaxLength(100);
        builder.Property(b => b.PassengerMobile).HasMaxLength(20);
        builder.Property(b => b.PassengerEmail).HasMaxLength(150);
        builder.Property(b => b.GroupBookingId).IsRequired(false);
        builder.HasIndex(b => b.GroupBookingId).HasFilter("[GroupBookingId] IS NOT NULL");

        builder.Property(b => b.EstimatedFare).HasColumnType("decimal(10,2)");
        builder.Property(b => b.ActualFare).HasColumnType("decimal(10,2)");
        builder.Property(b => b.DiscountAmount).HasColumnType("decimal(10,2)");
        builder.Property(b => b.TaxAmount).HasColumnType("decimal(10,2)");
        builder.Property(b => b.FinalFare).HasColumnType("decimal(10,2)");

        builder.HasOne(b => b.Customer)
            .WithMany(u => u.Bookings)
            .HasForeignKey(b => b.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Driver)
            .WithMany(d => d.Bookings)
            .HasForeignKey(b => b.DriverId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(b => b.Payment)
            .WithOne(p => p.Booking)
            .HasForeignKey<Payment>(p => p.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(b => b.Review)
            .WithOne(r => r.Booking)
            .HasForeignKey<Review>(r => r.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(b => b.StatusHistory)
            .WithOne(h => h.Booking)
            .HasForeignKey(h => h.BookingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
