using SafeDrive.Core.DTOs.Notifications;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service;

public class NotificationService(INotificationRepository repository) : INotificationService
{

    public async Task<NotificationResponseDto> CreateAsync(
        int userId,
        string title,
        string message,
        string? link = null)
    {
        // FR-27: saving through the repository also queues the notification email.
        var saved = await repository.CreateAsync(
            NotificationMappings.ToEntity(userId, title, message, link));
        return saved.ToDto();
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