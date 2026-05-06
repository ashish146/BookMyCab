using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;

namespace BookMyCab.Application.Interfaces;

public interface IAdminService
{
    Task<object> GetDashboardKpisAsync();
    Task<IEnumerable<User>> GetAllUsersAsync();
    Task<(bool Success, string Message)> ToggleUserActiveAsync(int userId);
    Task<(bool Success, string Message)> UpsertCabTypeAsync(CabType cabType);
    Task<(bool Success, string Message)> DeleteCabTypeAsync(int id);
    Task<(bool Success, string Message)> UpsertRentalPackageAsync(RentalPackage pkg);
    Task<(bool Success, string Message)> DeleteRentalPackageAsync(int id);
    Task<(bool Success, string Message)> UpsertCouponAsync(Coupon coupon);
    Task<(bool Success, string Message)> DeleteCouponAsync(int id);
    Task<IEnumerable<object>> GetRevenueReportAsync(DateTime from, DateTime to);
    Task<IEnumerable<object>> GetDriverPerformanceReportAsync(DateTime from, DateTime to);
    Task<(bool Success, string Message)> UpsertTourPackageAsync(TourPackage pkg);
    Task<(bool Success, string Message)> DeleteTourPackageAsync(int id);
    Task<(bool Success, string Message)> UpsertServiceOfferingAsync(ServiceOffering svc);
    Task<(bool Success, string Message)> DeleteServiceOfferingAsync(int id);

    // Feature 2: Fleet management
    Task<IEnumerable<Vehicle>> GetAllVehiclesAsync();
    Task<(bool Success, string Message)> UpdateVehicleExpiriesAsync(int vehicleId,
        DateTime? dlExpiry, DateTime? rcExpiry, DateTime? pucExpiry,
        DateTime? insuranceExpiry, DateTime? fitnessExpiry, DateTime? permitExpiry);

    // Feature 3: Fare config (handled via existing UpsertCabTypeAsync with new fields)

    // Feature 4: Booking heatmap
    Task<IEnumerable<object>> GetBookingMapDataAsync();

    // Feature 5: Coupon analytics
    Task<IEnumerable<object>> GetCouponAnalyticsAsync();

    // Feature 7: Customer retention
    Task<object> GetCustomerRetentionAsync(DateTime from, DateTime to);

    // Feature 8: Review moderation
    Task<IEnumerable<Review>> GetAllReviewsAsync(bool? flaggedOnly);
    Task<(bool Success, string Message)> FlagReviewAsync(int reviewId, string reason);
    Task<(bool Success, string Message)> UnflagReviewAsync(int reviewId);
    Task<(bool Success, string Message)> DeleteReviewAsync(int reviewId);

    // Feature 9: Dispute resolution
    Task<IEnumerable<Dispute>> GetAllDisputesAsync(string? status);
    Task<Dispute?> GetDisputeByIdAsync(int id);
    Task<(bool Success, string Message)> UpdateDisputeAsync(int disputeId, DisputeStatus status, string? adminNote, string? resolution, int adminUserId);

    // Feature 10: Blacklist
    Task<(bool Success, string Message)> BlacklistUserAsync(int userId, string reason);
    Task<(bool Success, string Message)> UnblacklistUserAsync(int userId);

    // Feature 11: Driver payouts
    Task<IEnumerable<DriverPayout>> GetPayoutsAsync(int? driverId);
    Task<(bool Success, string Message)> CreatePayoutAsync(DriverPayout payout);
    Task<(bool Success, string Message)> UpdatePayoutStatusAsync(int payoutId, PayoutStatus status, string? txRef, string? notes, int adminId);

    // Feature 12: System settings
    Task<IEnumerable<SystemSetting>> GetAllSettingsAsync();
    Task<(bool Success, string Message)> UpsertSettingAsync(string key, string value, string? description, string? group);

    // Feature 13: Cancellation policies
    Task<IEnumerable<CancellationPolicy>> GetCancellationPoliciesAsync();
    Task<(bool Success, string Message)> UpsertCancellationPolicyAsync(CancellationPolicy policy);
    Task<(bool Success, string Message)> DeleteCancellationPolicyAsync(int id);

    // Feature 14: Notification templates
    Task<IEnumerable<NotificationTemplate>> GetNotificationTemplatesAsync();
    Task<(bool Success, string Message)> UpsertNotificationTemplateAsync(NotificationTemplate template);

    // Feature 15: Service zones
    Task<IEnumerable<ServiceZone>> GetServiceZonesAsync();
    Task<(bool Success, string Message)> UpsertServiceZoneAsync(ServiceZone zone);
    Task<(bool Success, string Message)> DeleteServiceZoneAsync(int id);
}
