using SafeDrive.Core.DTOs.Coaching;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Mappings;

public static class CoachingMappings
{
    public static CoachingResponseDto ToDto(
        this CoachingSession coaching)
    {
        return new CoachingResponseDto(
            coaching.Id,
            coaching.DriverId,
            coaching.ManagerId,
            coaching.ScheduledAt,
            coaching.Topic,
            coaching.Status,
            coaching.Notes,
            coaching.CoachingSessionEvents
                .Select(e => e.DrivingEventId)
                .ToList()
        );
    }
    public static CoachingSession ToEntity(
            this ScheduleCoachingDto dto,
            int managerId)
    {
        return new CoachingSession
        {
            DriverId = dto.DriverId,
            ManagerId = managerId,
            ScheduledAt = dto.ScheduledAt,
            Topic = dto.Topic,
            Status = CoachingStatus.Scheduled
        };
    }
}
