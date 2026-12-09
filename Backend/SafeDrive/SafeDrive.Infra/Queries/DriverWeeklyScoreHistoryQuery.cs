using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;

namespace SafeDrive.Infra.Queries;

public static class DriverWeeklyScoreHistoryQuery
{
    public const int DefaultWeeks = 8;
    public const int MinWeeks = 1;
    public const int MaxWeeks = 52;

    public static DateTime ToUtcDate(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        return DateTime.SpecifyKind(utc.Date, DateTimeKind.Utc);
    }

    public static DateTime GetWeekStartUtc(DateTime date)
    {
        var utcDate = ToUtcDate(date);
        return DateTime.SpecifyKind(
            utcDate.AddDays(-(int)utcDate.DayOfWeek),
            DateTimeKind.Utc);
    }

    public static (DateTime FromUtc, DateTime ToUtc) ResolveDateRange(
        DateTime utcNow,
        int weeks = DefaultWeeks,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var todayUtc = ToUtcDate(utcNow);

        if (fromDate.HasValue && toDate.HasValue)
        {
            var from = ToUtcDate(fromDate.Value);
            var to = ToUtcDate(toDate.Value);

            if (from > to)
                throw new ArgumentException("FromDate cannot be after ToDate.", nameof(fromDate));

            return (from, to);
        }

        if (fromDate.HasValue)
        {
            var from = ToUtcDate(fromDate.Value);

            if (from > todayUtc)
                throw new ArgumentException(
                    "FromDate cannot be in the future when ToDate is not specified.",
                    nameof(fromDate));

            return (from, todayUtc);
        }

        ValidateWeeks(weeks);

        if (toDate.HasValue)
        {
            var to = ToUtcDate(toDate.Value);
            var toWeekStart = GetWeekStartUtc(to);
            var from = DateTime.SpecifyKind(
                toWeekStart.AddDays(-7 * (weeks - 1)),
                DateTimeKind.Utc);

            return (from, to);
        }

        var currentWeekStart = GetWeekStartUtc(todayUtc);
        var windowStart = DateTime.SpecifyKind(
            currentWeekStart.AddDays(-7 * (weeks - 1)),
            DateTimeKind.Utc);

        return (windowStart, todayUtc);
    }

    public static IQueryable<DriverScoreHistory> ApplyFilter(
        IQueryable<DriverScoreHistory> query,
        DateTime fromDate,
        DateTime toDate,
        int? driverId = null)
    {
        var from = ToUtcDate(fromDate);
        var toExclusive = DateTime.SpecifyKind(
            ToUtcDate(toDate).AddDays(1),
            DateTimeKind.Utc);

        query = query.Where(h => h.Date >= from && h.Date < toExclusive);

        if (driverId.HasValue)
            query = query.Where(h => h.DriverId == driverId.Value);

        return query;
    }

    public static RiskLevel DetermineRiskLevel(decimal score) => score switch
    {
        >= 80m => RiskLevel.Low,
        >= 60m => RiskLevel.Medium,
        _ => RiskLevel.High
    };

    public static List<DriverScoreHistoryDto> AggregateDriverWeeklyHistory(
        IEnumerable<DriverScoreHistory> entries,
        DateTime fromDate,
        DateTime toDate,
        int driverId)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        var from = ToUtcDate(fromDate);
        var to = ToUtcDate(toDate);

        return entries
            .Where(h => h.DriverId == driverId)
            .Select(h => (EntryDate: ToUtcDate(h.Date), h.Score))
            .Where(x => x.EntryDate >= from && x.EntryDate <= to)
            .GroupBy(x => GetWeekStartUtc(x.EntryDate))
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var averageScore = Math.Round(
                    g.Average(x => x.Score),
                    2,
                    MidpointRounding.AwayFromZero);

                return new DriverScoreHistoryDto(
                    g.Key,
                    averageScore,
                    DetermineRiskLevel(averageScore));
            })
            .ToList();
    }

    public static List<FleetScoreHistoryDto> AggregateFleetWeeklyHistory(
        IEnumerable<DriverScoreHistory> entries,
        DateTime fromDate,
        DateTime toDate)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var from = ToUtcDate(fromDate);
        var to = ToUtcDate(toDate);

        return entries
            .Select(h => (h.DriverId, EntryDate: ToUtcDate(h.Date), h.Score))
            .Where(x => x.EntryDate >= from && x.EntryDate <= to)
            .GroupBy(x => GetWeekStartUtc(x.EntryDate))
            .OrderBy(weekGroup => weekGroup.Key)
            .Select(weekGroup =>
            {
                var perDriverWeeklyAverages = weekGroup
                    .GroupBy(x => x.DriverId)
                    .Select(driverGroup => driverGroup.Average(x => x.Score));

                var fleetAverage = Math.Round(
                    perDriverWeeklyAverages.Average(),
                    2,
                    MidpointRounding.AwayFromZero);

                return new FleetScoreHistoryDto(weekGroup.Key, fleetAverage);
            })
            .ToList();
    }

    private static void ValidateWeeks(int weeks)
    {
        if (weeks < MinWeeks || weeks > MaxWeeks)
            throw new ArgumentOutOfRangeException(
                nameof(weeks),
                $"Weeks must be between {MinWeeks} and {MaxWeeks}.");
    }
}
