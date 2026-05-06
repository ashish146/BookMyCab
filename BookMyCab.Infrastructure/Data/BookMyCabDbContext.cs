using BookMyCab.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Infrastructure.Data;

public class BookMyCabDbContext(DbContextOptions<BookMyCabDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<CabType> CabTypes => Set<CabType>();
    public DbSet<RentalPackage> RentalPackages => Set<RentalPackage>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingStatusHistory> BookingStatusHistories => Set<BookingStatusHistory>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ContactInquiry> ContactInquiries => Set<ContactInquiry>();
    public DbSet<TourPackage> TourPackages => Set<TourPackage>();
    public DbSet<ServiceOffering> ServiceOfferings => Set<ServiceOffering>();
    public DbSet<AccountTransaction> AccountTransactions => Set<AccountTransaction>();
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<Dispute> Disputes => Set<Dispute>();
    public DbSet<DriverPayout> DriverPayouts => Set<DriverPayout>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<CancellationPolicy> CancellationPolicies => Set<CancellationPolicy>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<ServiceZone> ServiceZones => Set<ServiceZone>();
    public DbSet<ExtraCharge> ExtraCharges => Set<ExtraCharge>();
    public DbSet<PartialPaymentRecord> PartialPaymentRecords => Set<PartialPaymentRecord>();
    public DbSet<SavedAddress> SavedAddresses => Set<SavedAddress>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BookMyCabDbContext).Assembly);
    }
}
