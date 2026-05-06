using BookMyCab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookMyCab.Infrastructure.Configurations;

public class BankAccountConfiguration : IEntityTypeConfiguration<BankAccount>
{
    public void Configure(EntityTypeBuilder<BankAccount> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Name).HasMaxLength(100).IsRequired();
        builder.Property(b => b.AccountType).HasConversion<string>().HasMaxLength(20);
        builder.Property(b => b.AccountNumber).HasMaxLength(30);
        builder.Property(b => b.BankName).HasMaxLength(100);
        builder.Property(b => b.IFSCCode).HasMaxLength(20);
        builder.Property(b => b.Description).HasMaxLength(500);
        builder.Property(b => b.OpeningBalance).HasColumnType("decimal(12,2)");

        builder.HasMany(b => b.Transactions)
               .WithOne(t => t.BankAccount)
               .HasForeignKey(t => t.BankAccountId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
