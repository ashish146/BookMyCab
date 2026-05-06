namespace BookMyCab.Domain.Enums;

[Flags]
public enum UserRole { Admin = 1, Driver = 2, Customer = 4 }

public enum BookingStatus
{
    Pending,
    Confirmed,
    DriverAssigned,
    OnTrip,
    Completed,
    Cancelled,
    DriverChanged
}

public enum BookingType { OneWay, Rental }

public enum PaymentMethod { Cash, Card, UPI }

public enum PaymentStatus { Pending, PartiallyPaid, Paid, Refunded, Failed }

public enum DriverStatus { Pending, Approved, Rejected, Blocked }

public enum OnlineStatus { Online, Offline }

public enum RentalPackageType { Hourly, Daily, Weekly }

public enum DocumentType { DrivingLicense, Aadhar, PAN, VehicleRC, VehicleInsurance, VehiclePUC, VehicleFitness, VehiclePermit }

public enum NotificationType { BookingConfirmed, DriverAssigned, TripStarted, TripCompleted, BookingCancelled, General }

public enum TransactionType { Credit, Debit }

public enum TransactionSource { Booking, TourPackage, DriverPayout, Refund, Manual }

public enum BankAccountType { Cash, Bank, Digital }

public enum DisputeStatus { Open, UnderReview, Resolved, Closed }

public enum PayoutStatus { Pending, Processing, Paid, Cancelled }

public enum ExtraChargeType { Toll, Parking, Other }

public enum NotificationTemplateType
{
    BookingConfirmed,
    BookingCancelled,
    DriverAssigned,
    TripStarted,
    TripCompleted,
    DriverApproved,
    DriverRejected,
    DisputeRaised,
    DisputeResolved,
    PayoutProcessed
}
