using BookMyCab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookMyCab.Infrastructure.Configurations;

public class SavedAddressConfiguration : IEntityTypeConfiguration<SavedAddress>
{
    public void Configure(EntityTypeBuilder<SavedAddress> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Label).IsRequired().HasMaxLength(50);
        builder.Property(s => s.AddressLine).IsRequired().HasMaxLength(400);

        builder.HasOne(s => s.User)
            .WithMany(u => u.SavedAddresses)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
