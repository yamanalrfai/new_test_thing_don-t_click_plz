
using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Queries;

namespace SafeDrive.Infra.Repository;

public class DrivingEventRepository(AppDbContext db)
    : IDrivingEventRepository
{
    private IQueryable<DrivingEvent> WithTrip() =>
        db.DrivingEvents
            .Include(e => e.Trip)
                .ThenInclude(t => t!.Driver);

    public async Task<DrivingEvent> CreateAsync(
        DrivingEvent drivingEvent)
    {
        db.DrivingEvents.Add(drivingEvent);
        await db.SaveChangesAsync();

        return drivingEvent;
    }

    public Task<DrivingEvent?> GetByIdAsync(int eventId) =>
        WithTrip()
            .FirstOrDefaultAsync(e => e.Id == eventId);

    public Task<DrivingEvent?> GetWithTripAsync(int eventId) =>
        WithTrip()
            .Include(e => e.ReviewedBy)
            .FirstOrDefaultAsync(e => e.Id == eventId);

    public Task<List<DrivingEvent>> GetByTripIdAsync(int tripId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tripId);

        return WithTrip()
            .AsNoTracking()
            .Where(e => e.TripId == tripId)
            .OrderBy(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();
    }

    public Task<List<DrivingEvent>> GetByDriverIdAsync(int driverId) =>
        WithTrip()
            .AsNoTracking()
            .Where(e => e.Trip!.DriverId == driverId)
            .OrderByDescending(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();

    public Task<List<DrivingEvent>> GetByReviewStatusAsync(
        EventReviewStatus status) =>
        WithTrip()
            .AsNoTracking()
            .Where(e => e.ReviewStatus == status)
            .OrderByDescending(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();

    public Task<List<DrivingEvent>> GetByDateRangeAsync(
        DateTime fromDate,
        DateTime toDate)
    {
        var from = ToUtc(fromDate);
        var to = ToUtc(toDate);

        return WithTrip()
            .AsNoTracking()
            .Where(e =>
                e.OccurredAt >= from &&
                e.OccurredAt <= to)
            .OrderByDescending(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();
    }

    public Task<List<DrivingEvent>> GetByFilterAsync(
        DateTime fromDate,
        DateTime toDate,
        int? driverId = null,
        SeverityLevel? severity = null,
        bool includeDismissed = false)
    {
        return EventsByTypeQuery
            .ApplyFilter(
                WithTrip().AsNoTracking(),
                fromDate,
                toDate,
                driverId,
                severity,
                includeDismissed)
            .OrderByDescending(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();
    }

    public Task<List<DrivingEvent>> GetDisputedEventsAsync() =>
        WithTrip()
            .AsNoTracking()
            .Include(e => e.ReviewedBy)
            .Where(e =>
                e.ReviewStatus == EventReviewStatus.Disputed)
            .OrderBy(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync();

    public async Task UpdateAsync(DrivingEvent drivingEvent)
    {
        if (db.Entry(drivingEvent).State == EntityState.Detached)
            db.DrivingEvents.Update(drivingEvent);

        await db.SaveChangesAsync();
    }

    private static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
}
