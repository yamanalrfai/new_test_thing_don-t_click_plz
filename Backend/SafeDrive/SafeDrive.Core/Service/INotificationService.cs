using SafeDrive.Core.DTOs.Notifications;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Service;

public interface INotificationService
{
    Task<NotificationResponseDto> CreateAsync(
        int userId,
        string title,
        string message,
        string? link = null);

    Task<List<NotificationResponseDto>> GetMineAsync(
        int userId , bool unreadonly = false);

    Task<int> GetUnreadCountAsync(int userId);

    Task MarkAsReadAsync(
        int notificationId,
        int userId);
    Task MarkAllAsReadAsync(int userId);
    
}
