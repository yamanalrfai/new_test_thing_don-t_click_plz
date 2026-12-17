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
//====================
    public Task<List<Notification>> GetByUserIdAsync(int userId , bool unreadOnly = false)
    {
        var query = db.Notifications
        .AsNoTracking()
        .Where(n => n.UserId == userId);
        if(unreadOnly)
        query = query.Where(n => !n.IsRead);
        return query.OrderByDescending(n => n.CreatedAt)
        .ToListAsync();
    }
        
        
//===============
    public Task<Notification?> GetByIdAsync(int id) =>
        db.Notifications.FirstOrDefaultAsync(notification => notification.Id == id);

    public Task<int> GetUnreadCountAsync(int userId) => db.Notifications
        .CountAsync(notification => notification.UserId == userId && !notification.IsRead);

    public async Task UpdateAsync(Notification notification)
    {
        db.Notifications.Update(notification);
        await db.SaveChangesAsync();
    }
    public async Task MarkAllAsReadAsync(int userId)
    {
        await db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
          .ExecuteUpdateAsync(
            setters => setters.SetProperty(n => n.IsRead, true));
             }

     public async Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
{
    await db.Notifications.AddAsync(notification, cancellationToken);
    await db.SaveChangesAsync(cancellationToken);
}
}
