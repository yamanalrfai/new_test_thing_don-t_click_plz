using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Email;

namespace SafeDrive.Infra.Repository;

public class NotificationRepository(
    AppDbContext db,
    IBackgroundJobClient? backgroundJobs = null,
    ILogger<NotificationRepository>? logger = null) : INotificationRepository
{
    public async Task<Notification> CreateAsync(Notification notification)
    {
        db.Notifications.Add(notification);
        await db.SaveChangesAsync();

        // FR-27: every in-app notification is also emailed. A problem while queuing the
        // email must never fail the action that created the notification.
        if (backgroundJobs is not null)
        {
            try
            {
                backgroundJobs.Enqueue<NotificationEmailJob>(job => job.SendAsync(
                    notification.UserId, notification.Title, notification.Message));
            }
            catch (Exception ex)
            {
                logger?.LogError(ex,
                    "Could not queue the email for notification {NotificationId}.",
                    notification.Id);
            }
        }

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
