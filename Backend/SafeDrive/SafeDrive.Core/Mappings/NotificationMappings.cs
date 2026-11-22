using SafeDrive.Core.DTOs.Notifications;
using SafeDrive.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Mappings;

public static class NotificationMappings
{
    public static NotificationResponseDto ToDto(
        this Notification notification)
    {
        return new NotificationResponseDto(
            notification.Id,
            notification.UserId,
            notification.Title,
            notification.Message,
            notification.Link,
            notification.IsRead,
            notification.CreatedAt
        );
    }

    //Creates a notification based on the data passed internally by the services.
    public static Notification ToEntity(
        int userId,
        string title,
        string message,
        string? link = null)
    {
        return new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Link = link,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
    }
}
