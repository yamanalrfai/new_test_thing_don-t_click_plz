using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository;

public class DrivingEventRepository(AppDbContext db) : IDrivingEventRepository
{
    private IQueryable<DrivingEvent> WithTrip() => db.DrivingEvents
        .Include(e => e.Trip)
            .ThenInclude(t => t!.Driver);

    public async Task<DrivingEvent> CreateAsync(DrivingEvent drivingEvent)
    {
        db.DrivingEvents.Add(drivingEvent);
        await db.SaveChangesAsync();
        return drivingEvent;
    }

    public Task<DrivingEvent?> GetByIdAsync(int eventId) =>
        WithTrip().FirstOrDefaultAsync(e => e.Id == eventId);

    public Task<DrivingEvent?> GetWithTripAsync(int eventId) =>
        db.DrivingEvents
            .Include(e => e.Trip)
                .ThenInclude(t => t!.Driver)
            .Include(e => e.ReviewedBy)
            .FirstOrDefaultAsync(e => e.Id == eventId);

    public Task<List<DrivingEvent>> GetByTripIdAsync(int tripId) =>
        db.DrivingEvents
            .AsNoTracking()
            .Where(e => e.TripId == tripId)
            .OrderBy(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();

    public Task<List<DrivingEvent>> GetByDriverIdAsync(int driverId) =>
        db.DrivingEvents
            .AsNoTracking()
            .Include(e => e.Trip)
                .ThenInclude(t => t!.Driver)
            .Where(e => e.Trip.DriverId == driverId)
            .OrderByDescending(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();

    public Task<List<DrivingEvent>> GetByReviewStatusAsync(EventReviewStatus status) =>
        db.DrivingEvents
            .AsNoTracking()
            .Include(e => e.Trip)
                .ThenInclude(t => t!.Driver)
            .Where(e => e.ReviewStatus == status)
            .OrderByDescending(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();

    public Task<List<DrivingEvent>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate)
    {
        var from = ToUtc(fromDate);
        var to = ToUtc(toDate);

        return db.DrivingEvents
            .AsNoTracking()
            .Include(e => e.Trip)
                .ThenInclude(t => t!.Driver)
            .Where(e => e.OccurredAt >= from && e.OccurredAt <= to)
            .OrderByDescending(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();
    }

    public Task<List<DrivingEvent>> GetDisputedEventsAsync() =>
        WithTrip()
            .AsNoTracking()
            .Include(e => e.ReviewedBy)
            .Where(e => e.ReviewStatus == EventReviewStatus.Disputed)
            .OrderBy(e => e.OccurredAt)
            .ToListAsync();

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