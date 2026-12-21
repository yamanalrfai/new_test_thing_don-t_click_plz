
using Microsoft.Extensions.Logging;
using SafeDrive.Core.DTOs.Notifications;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service;

public class NotificationService(
    INotificationRepository repository,
    IUserRepository? userRepo = null,
    IEmailService? emailService = null,
    ILogger<NotificationService>? logger = null) : INotificationService
{
    public async Task<NotificationResponseDto> CreateAsync(
        int userId,
        string title,
        string message,
        string? link = null)
    {
        // The repository handles notification persistence
        // and any configured background email delivery.
        var notification = NotificationMappings.ToEntity(
            userId,
            title,
            message,
            link);

        var saved = await repository.CreateAsync(notification);

        return saved.ToDto();
    }

    public Task<List<NotificationResponseDto>> GetMineAsync(int userId)
    {
        return GetMineAsync(userId, false);
    }

    public async Task<List<NotificationResponseDto>> GetMineAsync(
        int userId,
        bool unreadOnly)
    {
        var notifications = await repository.GetByUserIdAsync(userId, unreadOnly);

        return notifications
            .Select(n => n.ToDto())
            .ToList();
    }

    public Task<int> GetUnreadCountAsync(int userId)
    {
        return repository.GetUnreadCountAsync(userId);
    }

    public async Task MarkAsReadAsync(
        int notificationId,
        int userId)
    {
        var notification = await repository.GetByIdAsync(notificationId)
            ?? throw new NotFoundException(
                $"Notification {notificationId} was not found.");

        if (notification.UserId != userId)
        {
            throw new ForbiddenException(
                "You cannot modify another user's notification.");
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await repository.UpdateAsync(notification);
        }
    }

    public async Task MarkAllAsReadAsync(int userId)
    {
        await repository.MarkAllAsReadAsync(userId);
    }
}
