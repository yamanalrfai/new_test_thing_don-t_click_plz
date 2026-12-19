using SafeDrive.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Repository;

public interface INotificationRepository
{
    Task<Notification> CreateAsync(
        Notification notification);

    Task<List<Notification>> GetByUserIdAsync(int userId , bool unreadOnly = false);

    Task<Notification?> GetByIdAsync(int id);

    Task<int> GetUnreadCountAsync(int userId);

    Task UpdateAsync(Notification notification);
    Task MarkAllAsReadAsync(int userId);
Task AddAsync(Notification notification, CancellationToken cancellationToken = default);
}
