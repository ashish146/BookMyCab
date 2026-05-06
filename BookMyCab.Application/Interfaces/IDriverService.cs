using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;

namespace BookMyCab.Application.Interfaces;

public interface IDriverService
{
    Task<(bool Success, string Message)> RegisterDriverAsync(int userId, string licenseNumber, string vehicleMake,
        string vehicleModel, string vehicleColor, string registrationNumber, int year, int cabTypeId);
    Task<Driver?> GetDriverByUserIdAsync(int userId);
    Task<Driver?> GetDriverByIdAsync(int id);
    Task<IEnumerable<Driver>> GetAllDriversAsync();
    Task<IEnumerable<Driver>> GetApprovedOnlineDriversAsync();
    Task<(bool Success, string Message)> ApproveDriverAsync(int driverId, string? remarks = null);
    Task<(bool Success, string Message)> RejectDriverAsync(int driverId, string remarks);
    Task<(bool Success, string Message)> BlockDriverAsync(int driverId, string? reason = null);
    Task<(bool Success, string Message)> UnblockDriverAsync(int driverId);
    Task<(bool Success, string Message)> RejectDocumentAsync(int documentId, string? reason = null);
    Task<OnlineStatus> ToggleOnlineStatusAsync(int driverId);
    Task<IEnumerable<Booking>> GetPendingRequestsAsync(int driverId);
    Task<IEnumerable<Booking>> GetDriverBookingsAsync(int driverId);
    Task<(bool Success, string Message)> AcceptBookingAsync(int bookingId, int driverId);
    Task<(bool Success, string Message)> RejectBookingAsync(int bookingId, int driverId);
    Task<(bool Success, string Message)> StartTripAsync(int bookingId, int driverId);
    Task<(bool Success, string Message)> EndTripAsync(int bookingId, int driverId, double actualKm);
    Task<object> GetEarningsSummaryAsync(int driverId);
    Task<(bool Success, string Message)> UploadDocumentAsync(int driverId, Domain.Enums.DocumentType type, string filePath, DateTime? expiryDate = null);
    Task<(bool Success, string Message)> VerifyDocumentAsync(int documentId);
    Task<(bool Success, string Message)> UpdateDriverAsync(int driverId, string fullName, string email, string phone,
        string licenseNumber, DateTime? licenseExpiry, string vehicleMake, string vehicleModel, string vehicleColor,
        string registrationNumber, int year, int cabTypeId,
        DateTime? insuranceExpiry = null, DateTime? pollutionExpiry = null,
        DateTime? fitnessExpiry = null, DateTime? rcExpiry = null, DateTime? permitExpiry = null);
    Task<(bool Success, string Message)> UpdateProfilePhotoAsync(int driverId, string photoPath);
    Task<(bool Success, string Message)> UpdateVehicleAsync(int driverId, string make, string model,
        string color, string registrationNumber, int year, int cabTypeId,
        DateTime? insuranceExpiry, DateTime? pollutionExpiry, DateTime? fitnessExpiry,
        DateTime? rcExpiry, DateTime? permitExpiry);
    Task<(bool Success, string Message)> UpdateDocumentExpiryAsync(int driverId, DocumentType type, DateTime expiryDate);
    Task<Booking?> GetActiveBookingAsync(int driverId);
    Task<Booking?> GetTripDetailAsync(int bookingId, int driverId);
    Task<IEnumerable<DriverPayout>> GetDriverPayoutsAsync(int driverId);
    Task<(bool Success, string Message)> RequestPayoutAsync(int driverId, decimal amount, DateTime periodFrom, DateTime periodTo);
    Task<(bool Success, string Message)> CancelAssignedTripAsync(int bookingId, int driverId, string reason);
    Task RecalculateRatingAsync(int driverId);
}
