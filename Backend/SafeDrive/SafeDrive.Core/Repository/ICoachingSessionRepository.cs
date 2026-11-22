using SafeDrive.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Repository;

public interface ICoachingSessionRepository
{
    Task<CoachingSession?> GetByIdAsync(int id);

    Task<List<CoachingSession>> GetAllAsync();

    Task<List<CoachingSession>> GetByDriverIdAsync(
        int driverId);

    Task<CoachingSession> CreateAsync(
        CoachingSession session);

    Task UpdateAsync(CoachingSession session);

    Task<List<DrivingEvent>> GetDriverEventsAsync(
        int driverId,
        List<int> eventIds);
}