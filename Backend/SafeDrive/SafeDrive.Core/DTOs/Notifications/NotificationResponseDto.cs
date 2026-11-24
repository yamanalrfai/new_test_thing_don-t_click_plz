using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Notifications;

public record NotificationResponseDto(
    int Id,
    int UserId,
    string Title,
    string Message,
    string? Link,
    bool IsRead,
    DateTime CreatedAt
);