using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Application.Services;

public class NotificationService(IUnitOfWork uow) : INotificationService
{
    public async Task CreateAsync(int userId, NotificationType type, string title, string message, int? bookingId = null)
    {
        await uow.Notifications.AddAsync(new Notification
        {
            UserId = userId,
            Type = type,
            Title = title,
            Message = message,
            RelatedBookingId = bookingId
        });
        await uow.SaveChangesAsync();
    }

    public async Task<int> GetUnreadCountAsync(int userId) =>
        await uow.Notifications.Query()
            .CountAsync(n => n.UserId == userId && !n.IsRead);

    public async Task MarkAllReadAsync(int userId)
    {
        var unread = await uow.Notifications.Query()
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync();

        foreach (var n in unread) { n.IsRead = true; uow.Notifications.Update(n); }
        await uow.SaveChangesAsync();
    }

    public async Task<IEnumerable<Notification>> GetAllAsync(int userId) =>
        await uow.Notifications.Query()
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(100)
            .ToListAsync();

    public async Task MarkReadAsync(int notificationId, int userId)
    {
        var n = await uow.Notifications.Query()
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);
        if (n == null || n.IsRead) return;
        n.IsRead = true;
        uow.Notifications.Update(n);
        await uow.SaveChangesAsync();
    }
}
