using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service;

public class DashboardService(
    IScoreHistoryRepository scoreHistoryRepository,
    IDrivingEventRepository drivingEventRepository,
    TimeProvider? timeProvider = null) : IDashboardService
{
    private const int DefaultWeeks = 8;
    private const int DefaultEventDays = 30;

    private DateTime UtcNow => (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime;

    public Task<AdminDashboardDto> GetAdminDashboardAsync()
    {
        throw new NotImplementedException();
    }

    public Task<SafetyManagerDashboardDto> GetSafetyManagerDashboardAsync()
    {
        throw new NotImplementedException();
    }

    public Task<DriverScorecardDto> GetDriverScorecardAsync(int driverId)
    {
        throw new NotImplementedException();
    }

    public async Task<List<FleetScoreHistoryDto>> GetFleetScoreHistoryAsync()
    {
        var todayUtc = DateTime.SpecifyKind(UtcNow.Date, DateTimeKind.Utc);
        var currentWeekStart = GetWeekStartUtc(todayUtc);
        var fromUtc = DateTime.SpecifyKind(
            currentWeekStart.AddDays(-7 * (DefaultWeeks - 1)),
            DateTimeKind.Utc);

        var histories = await scoreHistoryRepository.GetByDateRangeAsync(fromUtc, todayUtc);

        return histories
            .Select(h => (h.DriverId, EntryDate: ToUtcDate(h.Date), h.Score))
            .Where(x => x.EntryDate >= fromUtc && x.EntryDate <= todayUtc)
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

    public async Task<List<EventsByTypeDto>> GetEventsByTypeAsync()
    {
        var toUtc = ToUtc(UtcNow);
        var fromUtc = toUtc.AddDays(-DefaultEventDays);

        var events = await drivingEventRepository.GetByDateRangeAsync(fromUtc, toUtc);

        var countsByType = events
            .Where(e =>
                e.ReviewStatus != EventReviewStatus.Dismissed &&
                ToUtc(e.OccurredAt) >= fromUtc &&
                ToUtc(e.OccurredAt) <= toUtc)
            .GroupBy(e => e.Type)
            .ToDictionary(g => g.Key, g => g.Count());

        return Enum.GetValues<EventType>()
            .Select(type => new EventsByTypeDto(type, countsByType.GetValueOrDefault(type, 0)))
            .OrderByDescending(dto => dto.Count)
            .ThenBy(dto => dto.EventType)
            .ToList();
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static DateTime ToUtcDate(DateTime value) =>
        DateTime.SpecifyKind(ToUtc(value).Date, DateTimeKind.Utc);

    private static DateTime GetWeekStartUtc(DateTime date)
    {
        var utcDate = ToUtcDate(date);
        return DateTime.SpecifyKind(
            utcDate.AddDays(-(int)utcDate.DayOfWeek),
            DateTimeKind.Utc);
    }
}
