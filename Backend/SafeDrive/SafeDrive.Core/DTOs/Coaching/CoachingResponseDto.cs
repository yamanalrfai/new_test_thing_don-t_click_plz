using SafeDrive.Core.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Coaching;

public record CoachingResponseDto(
    int Id,
    int DriverId,
    int ManagerId,
    DateTime ScheduledAt,
    string Topic,
    CoachingStatus Status,
    string? Notes,
    List<int> DrivingEventIds
);
