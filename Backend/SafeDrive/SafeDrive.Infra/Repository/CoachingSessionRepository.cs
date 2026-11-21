using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Repository;

public class CoachingSessionRepository (AppDbContext db): ICoachingSessionRepository
{
  
    public Task<CoachingSession?> GetByIdAsync(int id)
    {
        throw new NotImplementedException();
    }

    public Task<List<CoachingSession>> GetAllAsync()
    {
        throw new NotImplementedException();
    }

    public Task<List<CoachingSession>> GetByDriverIdAsync(int driverId)
    {
        throw new NotImplementedException();
    }

    public Task<CoachingSession> CreateAsync(CoachingSession session)
    {
        throw new NotImplementedException();
    }

    public Task UpdateAsync(CoachingSession session)
    {
        throw new NotImplementedException();
    }

    public Task<List<DrivingEvent>> GetDriverEventsAsync(
        int driverId,
        List<int> eventIds)
    {
        throw new NotImplementedException();
    }

    public Task<List<DrivingEvent>> GetDriverEventsAsync(int driverId, List<int> eventIds)
    {
        throw new NotImplementedException();
    }

   
}
