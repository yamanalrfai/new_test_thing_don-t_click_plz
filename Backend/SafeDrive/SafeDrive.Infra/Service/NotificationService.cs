using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.DTOs.Notifications;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Core.Exceptions;
using System;
using SafeDrive.Infra.Migrations;
using System.Collections.Generic;
using System.Text;
using SafeDrive.Infra.Data;
using Microsoft.Extensions.Logging;

namespace SafeDrive.Infra.Service;

public class NotificationService( INotificationRepository repository,
    IUserRepository userRepo,
    IEmailService emailService,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task<NotificationResponseDto> CreateAsync(
        int userId,
        string title,
        string message,
        string? link = null)
    {
        var notification = new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Link = link,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await repository.CreateAsync(notification);

        return saved.ToDto();
    }


    public async Task<List<NotificationResponseDto>> GetMineAsync(
        int userId , bool unreadOnly =false)
    {
        var notifications = await repository
        .GetByUserIdAsync(userId , unreadOnly);
        return notifications
        .Select(n => n.ToDto())
        .ToList();
        
           
    }
public Task<int> GetUnreadCountAsync(int userId) =>
    repository.GetUnreadCountAsync(userId);

/// <summary>
/// 
/// </summary>

    public async Task MarkAsReadAsync(
        int notificationId,
        int userId)
    {
        
var notification = await repository.GetByIdAsync(notificationId)
 ?? throw new NotFoundException($"Notification {notificationId} was not found.");
 if(notification.UserId != userId) 
 throw new ForbiddenException("You cannot modify another user's notification.");
        if (!notification.IsRead)
        {
            notification.IsRead =true;
        }
         await repository.UpdateAsync(notification);
    }

    public async Task MarkAllAsReadAsync( int userId)
    {
        await repository.MarkAllAsReadAsync(userId);
    }

    //////
    public async Task CreateAndNotifyAsync(
    int userId,
    string? userEmail,
    string title,
    string message,
    bool sendEmail,
    CancellationToken cancellationToken = default)
{
    var notification = new Notification
    {
        UserId = userId,
        Title = title,
        Message = message,
        IsRead = false,
        CreatedAt = DateTime.UtcNow
    };

    await repository.AddAsync(notification, cancellationToken);

    if (sendEmail && !string.IsNullOrWhiteSpace(userEmail))
    {
        try
        {
            await emailService.SendAsync(
                userEmail,
                title,
                $"<p>{message}</p>",
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send notification email to {Email}", userEmail);
        }
    }
}
}