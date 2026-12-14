using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.DTOs.Reports;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Service;

public class ReportService(AppDbContext db) : IReportService
{
    public async Task<DriverScorecardReportDto> GetDriverScorecardAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        if (fromDate == default || toDate == default || fromDate > toDate)
            throw new ArgumentException("A valid date range is required.");

        if ((toDate - fromDate).TotalDays > 366)
            throw new ArgumentException("Date range cannot exceed 366 days.");

        var fromInclusive = fromDate;
        var toInclusive = toDate.TimeOfDay == TimeSpan.Zero
            ? toDate.Date.AddDays(1).AddTicks(-1)
            : toDate;

        var driver = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == driverId);

        if (driver is null)
            throw new NotFoundException($"Driver {driverId} was not found.");

        var trips = await db.Trips
            .AsNoTracking()
            .Where(t => t.DriverId == driverId &&
                        t.StartedAt >= fromInclusive &&
                        t.StartedAt <= toInclusive)
            .OrderBy(t => t.StartedAt)
            .Select(t => new ReportTripDto(
                t.Id,
                t.StartedAt,
                t.EndedAt,
                t.DistanceKm,
                t.Score))
            .ToListAsync();

        var eventTypes = await db.DrivingEvents
            .AsNoTracking()
            .Where(e => e.Trip.DriverId == driverId &&
                        e.OccurredAt >= fromInclusive &&
                        e.OccurredAt <= toInclusive &&
                        e.ReviewStatus != EventReviewStatus.Dismissed)
            .Select(e => e.Type)
            .ToListAsync();

        var eventSummaries = eventTypes
            .GroupBy(type => type)
            .Select(group => new ReportEventSummaryDto(
                group.Key.ToString(),
                group.Count()))
            .OrderBy(summary => summary.EventType)
            .ToList();

        var coachingSessions = await db.CoachingSessions
            .AsNoTracking()
            .Where(c => c.DriverId == driverId &&
                        c.ScheduledAt >= fromInclusive &&
                        c.ScheduledAt <= toInclusive)
            .OrderBy(c => c.ScheduledAt)
            .Select(c => new ReportCoachingSessionDto(
                c.Id,
                c.ScheduledAt,
                c.Topic,
                c.Status,
                c.Notes))
            .ToListAsync();

        var totalDistance = trips.Sum(t => t.DistanceKm);

        return new DriverScorecardReportDto(
            driver.Id,
            driver.FullName,
            fromDate,
            toDate,
            driver.CurrentScore,
            driver.RiskLevel.ToString(),
            totalDistance,
            trips,
            eventSummaries,
            coachingSessions);
    }

    public Task<byte[]> ExportPdfAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate)
    {
        throw new NotImplementedException();
    }

    public Task<byte[]> ExportExcelAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate)
    {
        throw new NotImplementedException();
    }
}
