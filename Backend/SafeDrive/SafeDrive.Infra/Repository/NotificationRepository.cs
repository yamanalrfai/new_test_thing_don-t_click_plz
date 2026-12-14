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
