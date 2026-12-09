using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;

namespace SafeDrive.Infra.Queries;

public static class EventsByTypeQuery
{
    public const int DefaultDays = 30;
    public const int MinDays = 1;
    public const int MaxDays = 365;

    public static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public static (DateTime FromUtc, DateTime ToUtc) ResolveDateRange(
        DateTime utcNow,
        int days = DefaultDays,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var nowUtc = ToUtc(utcNow);

        if (fromDate.HasValue && toDate.HasValue)
        {
            var from = ToUtc(fromDate.Value);
            var to = ToUtc(toDate.Value);

            if (from > to)
                throw new ArgumentException("FromDate cannot be after ToDate.", nameof(fromDate));

            return (from, to);
        }

        if (fromDate.HasValue)
        {
            var from = ToUtc(fromDate.Value);

            if (from > nowUtc)
                throw new ArgumentException(
                    "FromDate cannot be in the future when ToDate is not specified.",
                    nameof(fromDate));

            return (from, nowUtc);
        }

        ValidateDays(days);

        if (toDate.HasValue)
        {
            var to = ToUtc(toDate.Value);
            return (to.AddDays(-days), to);
        }

        return (nowUtc.AddDays(-days), nowUtc);
    }

    public static IQueryable<DrivingEvent> ApplyFilter(
        IQueryable<DrivingEvent> query,
        DateTime fromDate,
        DateTime toDate,
        int? driverId = null,
        SeverityLevel? severity = null,
        bool includeDismissed = false)
    {
        var from = ToUtc(fromDate);
        var to = ToUtc(toDate);

        query = query.Where(e => e.OccurredAt >= from && e.OccurredAt <= to);

        if (!includeDismissed)
            query = query.Where(e => e.ReviewStatus != EventReviewStatus.Dismissed);

        if (driverId.HasValue)
            query = query.Where(e => e.Trip != null && e.Trip.DriverId == driverId.Value);

        if (severity.HasValue)
            query = query.Where(e => e.Severity == severity.Value);

        return query;
    }

    public static List<EventsByTypeDto> Aggregate(
        IEnumerable<DrivingEvent> events,
        DateTime fromDate,
        DateTime toDate,
        int? driverId = null,
        SeverityLevel? severity = null,
        bool includeDismissed = false)
    {
        ArgumentNullException.ThrowIfNull(events);

        var from = ToUtc(fromDate);
        var to = ToUtc(toDate);

        var filtered = events.Where(e =>
        {
            var occurredAt = ToUtc(e.OccurredAt);
            if (occurredAt < from || occurredAt > to)
                return false;

            if (!includeDismissed && e.ReviewStatus == EventReviewStatus.Dismissed)
                return false;

            if (driverId.HasValue && (e.Trip is null || e.Trip.DriverId != driverId.Value))
                return false;

            if (severity.HasValue && e.Severity != severity.Value)
                return false;

            return true;
        });

        var countsByType = filtered
            .GroupBy(e => e.Type)
            .ToDictionary(g => g.Key, g => g.Count());

        return Enum.GetValues<EventType>()
            .Select(type => new EventsByTypeDto(type, countsByType.GetValueOrDefault(type, 0)))
            .OrderByDescending(dto => dto.Count)
            .ThenBy(dto => dto.EventType)
            .ToList();
    }

    private static void ValidateDays(int days)
    {
        if (days < MinDays || days > MaxDays)
            throw new ArgumentOutOfRangeException(
                nameof(days),
                $"Days must be between {MinDays} and {MaxDays}.");
    }
}
