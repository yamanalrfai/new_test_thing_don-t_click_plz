using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Repository;

public class NotificationRepository (AppDbContext db): INotificationRepository
{

    public Task<Notification> CreateAsync(Notification notification)
    {
        throw new NotImplementedException();
    }

    public Task<List<Notification>> GetByUserIdAsync(int userId)
    {
        throw new NotImplementedException();
    }

    public Task<Notification?> GetByIdAsync(int id)
    {
        throw new NotImplementedException();
    }

    public Task<int> GetUnreadCountAsync(int userId)
    {
        throw new NotImplementedException();
    }

    public Task UpdateAsync(Notification notification)
    {
        throw new NotImplementedException();
    }
}
