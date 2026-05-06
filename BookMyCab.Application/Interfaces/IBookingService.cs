using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;

namespace BookMyCab.Application.Interfaces;

public interface IBookingService
{
    Task<(bool Success, string Message, Booking? Booking)> CreateBookingAsync(Booking booking);
    Task<Booking?> GetBookingByIdAsync(int id);
    Task<Booking?> GetBookingByNumberAsync(string bookingNumber);
    Task<IEnumerable<Booking>> GetCustomerBookingsAsync(int customerId);
    Task<IEnumerable<Booking>> GetDriverBookingsAsync(int driverId);
    Task<IEnumerable<Booking>> GetAllBookingsAsync();
    Task<(bool Success, string Message)> CancelBookingAsync(int bookingId, int userId, string reason);
    Task<(bool Success, string Message)> UpdateBookingStatusAsync(int bookingId, BookingStatus status, int? changedByUserId = null, string? remarks = null);
    Task<(bool Success, string Message)> AssignDriverAsync(int bookingId, int driverId);
    Task<decimal> EstimateFareAsync(int cabTypeId, double distanceKm, int? rentalPackageId = null);
    Task<(bool Success, string Message, decimal Discount)> ApplyCouponAsync(string code, decimal orderAmount, int? userId = null);
    Task<(bool Success, string Message)> CreatePaymentAsync(int bookingId, PaymentMethod method);
    Task<(bool Success, string Message)> UpdateActualDistanceAsync(int bookingId, double actualDistanceKm, string? remarks, int changedByUserId, string? ipAddress = null);
    Task<(bool Success, string Message)> UpdatePaymentAsync(int bookingId, PaymentMethod method, decimal paidAmount, string? transactionReference, string? notes, PaymentStatus? forceStatus, int changedByUserId, string? ipAddress = null);
    Task<IEnumerable<AuditLog>> GetBookingAuditLogsAsync(int bookingId);
    Task<(bool Success, string Message)> SubmitReviewAsync(int bookingId, int customerId, int rating, string? comment);
    Task<(bool Success, string Message)> AddExtraChargeAsync(int bookingId, ExtraChargeType type, string? description, decimal amount, int changedByUserId, string? ipAddress = null);
    Task<(bool Success, string Message)> RemoveExtraChargeAsync(int bookingId, int extraChargeId, int changedByUserId, string? ipAddress = null);
}
