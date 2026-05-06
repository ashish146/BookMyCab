using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Infrastructure.Data;

namespace BookMyCab.Infrastructure.Repositories;

public class UnitOfWork(BookMyCabDbContext context) : IUnitOfWork
{
    public IRepository<User> Users { get; } = new Repository<User>(context);
    public IRepository<Driver> Drivers { get; } = new Repository<Driver>(context);
    public IRepository<Vehicle> Vehicles { get; } = new Repository<Vehicle>(context);
    public IRepository<CabType> CabTypes { get; } = new Repository<CabType>(context);
    public IRepository<RentalPackage> RentalPackages { get; } = new Repository<RentalPackage>(context);
    public IRepository<Booking> Bookings { get; } = new Repository<Booking>(context);
    public IRepository<BookingStatusHistory> BookingStatusHistories { get; } = new Repository<BookingStatusHistory>(context);
    public IRepository<Payment> Payments { get; } = new Repository<Payment>(context);
    public IRepository<Coupon> Coupons { get; } = new Repository<Coupon>(context);
    public IRepository<Review> Reviews { get; } = new Repository<Review>(context);
    public IRepository<Document> Documents { get; } = new Repository<Document>(context);
    public IRepository<Notification> Notifications { get; } = new Repository<Notification>(context);
    public IRepository<AuditLog> AuditLogs { get; } = new Repository<AuditLog>(context);
    public IRepository<ContactInquiry> ContactInquiries { get; } = new Repository<ContactInquiry>(context);
    public IRepository<TourPackage> TourPackages { get; } = new Repository<TourPackage>(context);
    public IRepository<ServiceOffering> ServiceOfferings { get; } = new Repository<ServiceOffering>(context);
    public IRepository<AccountTransaction> AccountTransactions { get; } = new Repository<AccountTransaction>(context);
    public IRepository<BankAccount> BankAccounts { get; } = new Repository<BankAccount>(context);
    public IRepository<Dispute> Disputes { get; } = new Repository<Dispute>(context);
    public IRepository<DriverPayout> DriverPayouts { get; } = new Repository<DriverPayout>(context);
    public IRepository<SystemSetting> SystemSettings { get; } = new Repository<SystemSetting>(context);
    public IRepository<CancellationPolicy> CancellationPolicies { get; } = new Repository<CancellationPolicy>(context);
    public IRepository<NotificationTemplate> NotificationTemplates { get; } = new Repository<NotificationTemplate>(context);
    public IRepository<ServiceZone> ServiceZones { get; } = new Repository<ServiceZone>(context);
    public IRepository<ExtraCharge> ExtraCharges { get; } = new Repository<ExtraCharge>(context);
    public IRepository<PartialPaymentRecord> PartialPaymentRecords { get; } = new Repository<PartialPaymentRecord>(context);
    public IRepository<SavedAddress> SavedAddresses { get; } = new Repository<SavedAddress>(context);

    public Task<int> SaveChangesAsync() => context.SaveChangesAsync();

    public void Dispose() => context.Dispose();
}
