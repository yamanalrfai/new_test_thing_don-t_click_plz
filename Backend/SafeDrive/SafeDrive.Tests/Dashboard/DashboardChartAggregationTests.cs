using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Infra.Queries;

namespace SafeDrive.Tests.Dashboard;

public class DashboardChartAggregationTests
{
    private static readonly DateTime FixedUtcNow = new(2026, 12, 9, 14, 30, 0, DateTimeKind.Utc); // Wednesday

    [Theory]
    [InlineData(2026, 12, 6, 2026, 12, 6)]  // Sunday -> same Sunday
    [InlineData(2026, 12, 9, 2026, 12, 6)]  // Wednesday -> Sunday
    [InlineData(2026, 12, 12, 2026, 12, 6)] // Saturday -> Sunday
    public void GetWeekStartUtc_ReturnsSundayStartOfWeek(
        int year, int month, int day,
        int expectedYear, int expectedMonth, int expectedDay)
    {
        var input = new DateTime(year, month, day, 15, 45, 0, DateTimeKind.Utc);

        var weekStart = DriverWeeklyScoreHistoryQuery.GetWeekStartUtc(input);

        Assert.Equal(new DateTime(expectedYear, expectedMonth, expectedDay, 0, 0, 0, DateTimeKind.Utc), weekStart);
        Assert.Equal(DateTimeKind.Utc, weekStart.Kind);
        Assert.Equal(DayOfWeek.Sunday, weekStart.DayOfWeek);
    }

    [Fact]
    public void ResolveWeeklyDateRange_Default8Weeks_StartsSevenWeeksBeforeCurrentSunday()
    {
        var (fromUtc, toUtc) = DriverWeeklyScoreHistoryQuery.ResolveDateRange(FixedUtcNow);

        // Current week starts Sunday 2026-12-06; 7 weeks prior is Sunday 2026-10-18 (8 weeks total)
        Assert.Equal(new DateTime(2026, 10, 18, 0, 0, 0, DateTimeKind.Utc), fromUtc);
        Assert.Equal(new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc), toUtc);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(53)]
    public void ResolveWeeklyDateRange_InvalidWeeks_ThrowsArgumentOutOfRange(int weeks)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DriverWeeklyScoreHistoryQuery.ResolveDateRange(FixedUtcNow, weeks));
    }

    [Fact]
    public void ResolveWeeklyDateRange_FromAfterTo_ThrowsArgumentException()
    {
        var from = new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        Assert.Throws<ArgumentException>(() =>
            DriverWeeklyScoreHistoryQuery.ResolveDateRange(FixedUtcNow, fromDate: from, toDate: to));
    }

    [Theory]
    [InlineData(100, RiskLevel.Low)]
    [InlineData(80, RiskLevel.Low)]
    [InlineData(79.99, RiskLevel.Medium)]
    [InlineData(60, RiskLevel.Medium)]
    [InlineData(59.99, RiskLevel.High)]
    [InlineData(0, RiskLevel.High)]
    public void DetermineRiskLevel_AppliesFr17Thresholds(decimal score, RiskLevel expected)
    {
        Assert.Equal(expected, DriverWeeklyScoreHistoryQuery.DetermineRiskLevel(score));
    }

    [Fact]
    public void AggregateFleetWeeklyHistory_AveragesPerDriverFirstThenAcrossFleet_AndExcludesOutOfRange()
    {
        var (fromUtc, toUtc) = DriverWeeklyScoreHistoryQuery.ResolveDateRange(FixedUtcNow, weeks: 8);

        var entries = new List<DriverScoreHistory>
        {
            // Outside window (Saturday before week 1 Sunday 2026-10-18) -> excluded
            CreateHistory(1, new DateTime(2026, 10, 17, 0, 0, 0, DateTimeKind.Utc), 10m),
            // Future date -> excluded
            CreateHistory(1, new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), 10m),

            // Week of 2026-11-29:
            // Driver 1 has 3 entries (90, 90, 90) -> driver avg = 90
            // Driver 2 has 1 entry (50) -> driver avg = 50
            // Fair fleet avg = (90 + 50) / 2 = 70.00 (not skewed by Driver 1 having 3 rows)
            CreateHistory(1, new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc), 90m),
            CreateHistory(1, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), 90m),
            CreateHistory(1, new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc), 90m),
            CreateHistory(2, new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc), 50m),

            // Week of 2026-12-06 (out of chronological order in input):
            // Driver 1: 70.12, Driver 2: 70.13 -> avg = 70.125 -> rounds half away from zero = 70.13
            CreateHistory(1, new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), 70.12m),
            CreateHistory(2, new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc), 70.13m),

            // Week of 2026-10-18 (first included week boundary):
            CreateHistory(1, new DateTime(2026, 10, 18, 0, 0, 0, DateTimeKind.Utc), 85m)
        };

        var result = DriverWeeklyScoreHistoryQuery.AggregateFleetWeeklyHistory(entries, fromUtc, toUtc);

        Assert.Equal(3, result.Count);
        Assert.Equal(new DateTime(2026, 10, 18, 0, 0, 0, DateTimeKind.Utc), result[0].WeekStart);
        Assert.Equal(85m, result[0].AverageScore);

        Assert.Equal(new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc), result[1].WeekStart);
        Assert.Equal(70m, result[1].AverageScore);

        Assert.Equal(new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), result[2].WeekStart);
        Assert.Equal(70.13m, result[2].AverageScore);
    }

    [Fact]
    public void AggregateDriverWeeklyHistory_FiltersByDriver_ComputesWeeklyAveragesAndRiskLevels()
    {
        var (fromUtc, toUtc) = DriverWeeklyScoreHistoryQuery.ResolveDateRange(FixedUtcNow, weeks: 8);

        var entries = new List<DriverScoreHistory>
        {
            // Different driver -> ignored
            CreateHistory(99, new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc), 20m),
            // Driver 7 week 2026-12-06: (80 + 90) / 2 = 85 -> Low
            CreateHistory(7, new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), 80m),
            CreateHistory(7, new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc), 90m),
            // Driver 7 week 2026-11-29: (50 + 60) / 2 = 55 -> High
            CreateHistory(7, new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc), 50m),
            CreateHistory(7, new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc), 60m),
            // Driver 7 week 2026-11-22: 72 -> Medium
            CreateHistory(7, new DateTime(2026, 11, 25, 0, 0, 0, DateTimeKind.Utc), 72m)
        };

        var result = DriverWeeklyScoreHistoryQuery.AggregateDriverWeeklyHistory(entries, fromUtc, toUtc, driverId: 7);

        Assert.Equal(3, result.Count);
        Assert.Equal(new DateTime(2026, 11, 22, 0, 0, 0, DateTimeKind.Utc), result[0].Date);
        Assert.Equal(72m, result[0].Score);
        Assert.Equal(RiskLevel.Medium, result[0].RiskLevel);

        Assert.Equal(new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc), result[1].Date);
        Assert.Equal(55m, result[1].Score);
        Assert.Equal(RiskLevel.High, result[1].RiskLevel);

        Assert.Equal(new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), result[2].Date);
        Assert.Equal(85m, result[2].Score);
        Assert.Equal(RiskLevel.Low, result[2].RiskLevel);
    }

    [Fact]
    public void EventsByTypeQuery_Default30Days_ExcludesDismissedAndOutOfRange_IncludesZeroCountTypes()
    {
        var (fromUtc, toUtc) = EventsByTypeQuery.ResolveDateRange(FixedUtcNow);

        Assert.Equal(FixedUtcNow.AddDays(-30), fromUtc);
        Assert.Equal(FixedUtcNow, toUtc);

        var events = new List<DrivingEvent>
        {
            CreateEvent(EventType.Speeding, SeverityLevel.High, FixedUtcNow.AddDays(-1), EventReviewStatus.New),
            CreateEvent(EventType.Speeding, SeverityLevel.Medium, FixedUtcNow.AddDays(-5), EventReviewStatus.Accepted),
            CreateEvent(EventType.Speeding, SeverityLevel.Low, FixedUtcNow.AddDays(-2), EventReviewStatus.Dismissed), // excluded
            CreateEvent(EventType.HarshBraking, SeverityLevel.High, FixedUtcNow.AddDays(-3), EventReviewStatus.Disputed),
            CreateEvent(EventType.HarshBraking, SeverityLevel.Low, FixedUtcNow.AddDays(-10), EventReviewStatus.Reviewed),
            CreateEvent(EventType.HarshBraking, SeverityLevel.Medium, FixedUtcNow.AddDays(-29), EventReviewStatus.New),
            CreateEvent(EventType.PhoneUse, SeverityLevel.High, FixedUtcNow.AddDays(-31), EventReviewStatus.New), // too old
            CreateEvent(EventType.SharpTurn, SeverityLevel.Low, FixedUtcNow.AddMinutes(1), EventReviewStatus.New) // future
        };

        var result = EventsByTypeQuery.Aggregate(events, fromUtc, toUtc);

        Assert.Equal(5, result.Count);
        Assert.Equal(EventType.HarshBraking, result[0].EventType);
        Assert.Equal(3, result[0].Count);
        Assert.Equal(EventType.Speeding, result[1].EventType);
        Assert.Equal(2, result[1].Count);
        Assert.Equal(0, result.Single(x => x.EventType == EventType.HarshAcceleration).Count);
        Assert.Equal(0, result.Single(x => x.EventType == EventType.SharpTurn).Count);
        Assert.Equal(0, result.Single(x => x.EventType == EventType.PhoneUse).Count);
    }

    [Fact]
    public void EventsByTypeQuery_SupportsDriverSeverityAndIncludeDismissedFilters()
    {
        var fromUtc = FixedUtcNow.AddDays(-30);
        var toUtc = FixedUtcNow;

        var events = new List<DrivingEvent>
        {
            CreateEvent(EventType.PhoneUse, SeverityLevel.High, FixedUtcNow.AddDays(-2), EventReviewStatus.New, driverId: 10),
            CreateEvent(EventType.PhoneUse, SeverityLevel.High, FixedUtcNow.AddDays(-2), EventReviewStatus.Dismissed, driverId: 10),
            CreateEvent(EventType.PhoneUse, SeverityLevel.Low, FixedUtcNow.AddDays(-2), EventReviewStatus.New, driverId: 10),
            CreateEvent(EventType.PhoneUse, SeverityLevel.High, FixedUtcNow.AddDays(-2), EventReviewStatus.New, driverId: 20)
        };

        var filtered = EventsByTypeQuery.Aggregate(
            events,
            fromUtc,
            toUtc,
            driverId: 10,
            severity: SeverityLevel.High,
            includeDismissed: true);

        Assert.Equal(2, filtered.Single(x => x.EventType == EventType.PhoneUse).Count);
        Assert.Equal(0, filtered.Single(x => x.EventType == EventType.Speeding).Count);
    }

    private static DriverScoreHistory CreateHistory(int driverId, DateTime date, decimal score) => new()
    {
        DriverId = driverId,
        Date = date,
        Score = score,
        RiskLevel = DriverWeeklyScoreHistoryQuery.DetermineRiskLevel(score)
    };

    private static DrivingEvent CreateEvent(
        EventType type,
        SeverityLevel severity,
        DateTime occurredAt,
        EventReviewStatus status,
        int driverId = 1) => new()
        {
            Type = type,
            Severity = severity,
            OccurredAt = occurredAt,
            ReviewStatus = status,
            TripId = driverId,
            Trip = new Trip { Id = driverId, DriverId = driverId }
        };
}
