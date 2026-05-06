using BookMyCab.Domain.Entities;

namespace BookMyCab.Application.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IRepository<User> Users { get; }
    IRepository<Driver> Drivers { get; }
    IRepository<Vehicle> Vehicles { get; }
    IRepository<CabType> CabTypes { get; }
    IRepository<RentalPackage> RentalPackages { get; }
    IRepository<Booking> Bookings { get; }
    IRepository<BookingStatusHistory> BookingStatusHistories { get; }
    IRepository<Payment> Payments { get; }
    IRepository<Coupon> Coupons { get; }
    IRepository<Review> Reviews { get; }
    IRepository<Document> Documents { get; }
    IRepository<Notification> Notifications { get; }
    IRepository<AuditLog> AuditLogs { get; }
    IRepository<ContactInquiry> ContactInquiries { get; }
    IRepository<TourPackage> TourPackages { get; }
    IRepository<ServiceOffering> ServiceOfferings { get; }
    IRepository<AccountTransaction> AccountTransactions { get; }
    IRepository<BankAccount> BankAccounts { get; }
    IRepository<Dispute> Disputes { get; }
    IRepository<DriverPayout> DriverPayouts { get; }
    IRepository<SystemSetting> SystemSettings { get; }
    IRepository<CancellationPolicy> CancellationPolicies { get; }
    IRepository<NotificationTemplate> NotificationTemplates { get; }
    IRepository<ServiceZone> ServiceZones { get; }
    IRepository<ExtraCharge> ExtraCharges { get; }
    IRepository<PartialPaymentRecord> PartialPaymentRecords { get; }
    IRepository<SavedAddress> SavedAddresses { get; }
    Task<int> SaveChangesAsync();
}
