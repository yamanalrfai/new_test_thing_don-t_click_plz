
using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository;

public class DrivingEventRepository(AppDbContext db) : IDrivingEventRepository
{
    private IQueryable<DrivingEvent> WithTrip() => db.DrivingEvents
        .Include(drivingEvent => drivingEvent.Trip)
        .ThenInclude(trip => trip!.Driver);

    public Task<DrivingEvent?> GetByIdAsync(int eventId) =>
        WithTrip().FirstOrDefaultAsync(drivingEvent => drivingEvent.Id == eventId);

    public Task<DrivingEvent?> GetWithTripAsync(int eventId) =>
        WithTrip().FirstOrDefaultAsync(drivingEvent => drivingEvent.Id == eventId);

    public Task<List<DrivingEvent>> GetByTripIdAsync(int tripId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tripId);

        return WithTrip()
            .AsNoTracking()
            .Where(drivingEvent => drivingEvent.TripId == tripId)
            .ToListAsync();
    }

    public Task<List<DrivingEvent>> GetByDriverIdAsync(int driverId) =>
        WithTrip()
            .Where(drivingEvent => drivingEvent.Trip.DriverId == driverId)
            .ToListAsync();

    public Task<List<DrivingEvent>> GetByReviewStatusAsync(EventReviewStatus status) =>
        WithTrip()
            .Where(drivingEvent => drivingEvent.ReviewStatus == status)
            .ToListAsync();

    public Task<List<DrivingEvent>> GetByDateRangeAsync(
        DateTime fromDate, DateTime toDate) =>
        WithTrip()
            .Where(drivingEvent =>
                drivingEvent.OccurredAt >= fromDate &&
                drivingEvent.OccurredAt <= toDate)
            .ToListAsync();

    public async Task<DrivingEvent> CreateAsync(DrivingEvent drivingEvent)
    {
        db.DrivingEvents.Add(drivingEvent);
        await db.SaveChangesAsync();
        return drivingEvent;
    }

    public Task<List<DrivingEvent>> GetDisputedEventsAsync() =>
        WithTrip()
            .AsNoTracking()
            .Include(drivingEvent => drivingEvent.ReviewedBy)
            .Where(drivingEvent =>
                drivingEvent.ReviewStatus == EventReviewStatus.Disputed)
            .OrderBy(drivingEvent => drivingEvent.OccurredAt)
            .ToListAsync();

    public async Task UpdateAsync(DrivingEvent drivingEvent)
    {
        await db.SaveChangesAsync();
    }
}
