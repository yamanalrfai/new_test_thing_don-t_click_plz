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
    public async Task<DrivingEvent> CreateAsync(DrivingEvent drivingEvent)
    {
        db.DrivingEvents.Add(drivingEvent);
        await db.SaveChangesAsync();
        return drivingEvent;
    }

    public Task<DrivingEvent?> GetByIdAsync(int eventId) =>
        WithTrip().FirstOrDefaultAsync(drivingEvent => drivingEvent.Id == eventId);
    public Task<DrivingEvent?> GetByIdAsync(int id) =>
        db.DrivingEvents.FirstOrDefaultAsync(e => e.Id == id);

    public Task<DrivingEvent?> GetWithTripAsync(int eventId) => GetByIdAsync(eventId);
    public Task<DrivingEvent?> GetWithTripAsync(int id) =>
        db.DrivingEvents
            .Include(e => e.Trip)
                .ThenInclude(t => t.Driver)
            .Include(e => e.ReviewedBy)
            .FirstOrDefaultAsync(e => e.Id == id);

    public Task<List<DrivingEvent>> GetByTripIdAsync(int tripId) =>
        WithTrip().Where(drivingEvent => drivingEvent.TripId == tripId).ToListAsync();
        db.DrivingEvents
            .AsNoTracking()
            .Where(e => e.TripId == tripId)
            .OrderBy(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();

    public Task<List<DrivingEvent>> GetByDriverIdAsync(int driverId) =>
        WithTrip().Where(drivingEvent => drivingEvent.Trip.DriverId == driverId).ToListAsync();
        db.DrivingEvents
            .AsNoTracking()
            .Include(e => e.Trip)
                .ThenInclude(t => t.Driver)
            .Where(e => e.Trip.DriverId == driverId)
            .OrderByDescending(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();

    public Task<List<DrivingEvent>> GetByReviewStatusAsync(EventReviewStatus status) =>
        WithTrip().Where(drivingEvent => drivingEvent.ReviewStatus == status).ToListAsync();

    public Task<List<DrivingEvent>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate) =>
        WithTrip().Where(drivingEvent => drivingEvent.OccurredAt >= fromDate &&
                                         drivingEvent.OccurredAt <= toDate).ToListAsync();
        db.DrivingEvents
            .AsNoTracking()
            .Include(e => e.Trip)
                .ThenInclude(t => t.Driver)
            .Where(e => e.ReviewStatus == status)
            .OrderByDescending(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();

    public async Task<DrivingEvent> CreateAsync(DrivingEvent drivingEvent)
    public Task<List<DrivingEvent>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate)
    {
        db.DrivingEvents.Add(drivingEvent);
        await db.SaveChangesAsync();
        return drivingEvent;
    }
        var from = ToUtc(fromDate);
        var to = ToUtc(toDate);

    public Task<List<DrivingEvent>> GetDisputedEventsAsync() => WithTrip()
        return db.DrivingEvents
        .AsNoTracking()
        .Include(drivingEvent => drivingEvent.ReviewedBy)
        .Where(drivingEvent => drivingEvent.ReviewStatus == EventReviewStatus.Disputed)
        .OrderBy(drivingEvent => drivingEvent.OccurredAt)
            .Include(e => e.Trip)
                .ThenInclude(t => t.Driver)
            .Where(e => e.OccurredAt >= from && e.OccurredAt <= to)
            .OrderByDescending(e => e.OccurredAt)
            .ThenBy(e => e.Id)
        .ToListAsync();
    }

    public async Task UpdateAsync(DrivingEvent drivingEvent)
    {
        if (db.Entry(drivingEvent).State == EntityState.Detached)
            db.DrivingEvents.Update(drivingEvent);

        await db.SaveChangesAsync();
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
