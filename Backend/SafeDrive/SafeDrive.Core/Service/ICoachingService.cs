using SafeDrive.Core.DTOs.Coaching;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Service;

public interface ICoachingService
{
    Task<CoachingResponseDto> ScheduleAsync(
        int managerId,
        ScheduleCoachingDto dto);

    Task<CoachingResponseDto?> GetByIdAsync(
        int id,
        int currentUserId,
        bool canViewAll);

    Task<List<CoachingResponseDto>> GetAllAsync();

    Task<List<CoachingResponseDto>> GetByDriverIdAsync(
        int driverId);

    Task<CoachingResponseDto> RescheduleAsync(
        int id,
        RescheduleCoachingDto dto);

    Task<CoachingResponseDto> CompleteAsync(
        int id,
        CompleteCoachingDto dto);

    Task<CoachingResponseDto> MarkMissedAsync(int id);
}
