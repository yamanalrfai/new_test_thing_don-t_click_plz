using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Coaching;

public record ScheduleCoachingDto(
    int DriverId,
    DateTime ScheduledAt,
    string Topic,
    List<int> DrivingEventIds
);