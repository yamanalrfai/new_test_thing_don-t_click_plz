using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository;

public class NotificationRepository(AppDbContext db) : INotificationRepository
{
    public async Task<Notification> CreateAsync(Notification notification)
    {
        db.Notifications.Add(notification);
        await db.SaveChangesAsync();
        return notification;
    }

    public Task<List<Notification>> GetByUserIdAsync(int userId) => db.Notifications
        .AsNoTracking()
        .Where(notification => notification.UserId == userId)
        .OrderByDescending(notification => notification.CreatedAt)
        .ToListAsync();

    public Task<Notification?> GetByIdAsync(int id) =>
        db.Notifications.FirstOrDefaultAsync(notification => notification.Id == id);

    public Task<int> GetUnreadCountAsync(int userId) => db.Notifications
        .CountAsync(notification => notification.UserId == userId && !notification.IsRead);

    public async Task UpdateAsync(Notification notification)
    {
        await db.SaveChangesAsync();
    }
}
