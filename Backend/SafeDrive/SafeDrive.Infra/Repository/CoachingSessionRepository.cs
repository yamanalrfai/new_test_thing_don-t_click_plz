using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository;

public class CoachingSessionRepository(AppDbContext db) : ICoachingSessionRepository
{
    private IQueryable<CoachingSession> WithDetails() => db.CoachingSessions
        .Include(session => session.CoachingSessionEvents);

    public Task<CoachingSession?> GetByIdAsync(int id) =>
        WithDetails().FirstOrDefaultAsync(session => session.Id == id);

    public Task<List<CoachingSession>> GetAllAsync() =>
        WithDetails()
            .OrderBy(session => session.ScheduledAt)
            .ToListAsync();

    public Task<List<CoachingSession>> GetByDriverIdAsync(int driverId) =>
        WithDetails()
            .Where(session => session.DriverId == driverId)
            .OrderBy(session => session.ScheduledAt)
            .ToListAsync();

    public async Task<CoachingSession> CreateAsync(CoachingSession session)
    {
        db.CoachingSessions.Add(session);
        await db.SaveChangesAsync();
        return (await GetByIdAsync(session.Id))!;
    }

    public async Task UpdateAsync(CoachingSession session)
    {
        await db.SaveChangesAsync();
    }

    public Task<List<DrivingEvent>> GetDriverEventsAsync(int driverId, List<int> eventIds) =>
        db.DrivingEvents
            .Where(drivingEvent => eventIds.Contains(drivingEvent.Id) &&
                                   drivingEvent.Trip.DriverId == driverId)
            .ToListAsync();
}
