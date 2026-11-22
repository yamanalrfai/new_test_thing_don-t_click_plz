using SafeDrive.Core.DTOs.Notifications;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service;

public class NotificationService(INotificationRepository repository) : INotificationService
{

    public Task<NotificationResponseDto> CreateAsync(
        int userId,
        string title,
        string message,
        string? link = null)
    {
        throw new NotImplementedException();
    }

    public Task<List<NotificationResponseDto>> GetMineAsync(
        int userId)
    {
        throw new NotImplementedException();
    }

    public Task<int> GetUnreadCountAsync(int userId)
    {
        throw new NotImplementedException();
    }

    public Task MarkAsReadAsync(
        int notificationId,
        int userId)
    {
        throw new NotImplementedException();
    }
}