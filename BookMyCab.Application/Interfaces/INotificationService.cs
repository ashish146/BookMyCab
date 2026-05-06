using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;

namespace BookMyCab.Application.Interfaces;

public interface INotificationService
{
    Task CreateAsync(int userId, NotificationType type, string title, string message, int? bookingId = null);
    Task<int> GetUnreadCountAsync(int userId);
    Task MarkAllReadAsync(int userId);
    Task<IEnumerable<Notification>> GetAllAsync(int userId);
    Task MarkReadAsync(int notificationId, int userId);
}
