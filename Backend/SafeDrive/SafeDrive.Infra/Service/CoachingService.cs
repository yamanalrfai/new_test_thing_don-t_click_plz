using SafeDrive.Core.DTOs.Coaching;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service;

public class CoachingService (ICoachingSessionRepository repository): ICoachingService
{

    public Task<CoachingResponseDto> ScheduleAsync(
        int managerId,
        ScheduleCoachingDto dto)
    {
        throw new NotImplementedException();
    }

    public Task<CoachingResponseDto?> GetByIdAsync(
        int id,
        int currentUserId,
        bool canViewAll)
    {
        throw new NotImplementedException();
    }

    public Task<List<CoachingResponseDto>> GetAllAsync()
    {
        throw new NotImplementedException();
    }

    public Task<List<CoachingResponseDto>> GetByDriverIdAsync(
        int driverId)
    {
        throw new NotImplementedException();
    }

    public Task<CoachingResponseDto> RescheduleAsync(
        int id,
        RescheduleCoachingDto dto)
    {
        throw new NotImplementedException();
    }

    public Task<CoachingResponseDto> CompleteAsync(
        int id,
        CompleteCoachingDto dto)
    {
        throw new NotImplementedException();
    }

    public Task<CoachingResponseDto> MarkMissedAsync(int id)
    {
        throw new NotImplementedException();
    }
}
