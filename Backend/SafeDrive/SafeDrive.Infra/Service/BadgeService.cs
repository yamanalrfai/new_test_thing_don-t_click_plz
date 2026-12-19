using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SafeDrive.Core.DTOs.Badges;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service;

public sealed class BadgeService(
    IBadgeRepository badgeRepository,
    IDriverBadgeRepository driverBadgeRepository,
    IUserRepository userRepository,
    ITripRepository tripRepository,
    IDrivingEventRepository drivingEventRepository,
    IScoreHistoryRepository scoreHistoryRepository,
    INotificationService notificationService,
    TimeProvider timeProvider,
    ILogger<BadgeService>? logger = null) : IBadgeService
{
    private const int SmoothDriverWindowDays = 7;
    private const int CleanMonthWindowDays = 30;
    private const decimal CleanMonthMinimumScore = 90m;
    private const string BadgeNotificationLink = "/badges";

    private static readonly (string Name, string Description, string Icon)[] DefaultBadges =
    [
        (BadgeNames.SmoothDriver, "Completed a week of driving with zero harsh braking events.", "shield-check"),
        (BadgeNames.CleanMonth, "Maintained a safety score of 90 or above across 30 days.", "award"),
        (BadgeNames.MostImproved, "Achieved the highest safety score improvement this month.", "trending-up")
    ];

    public async Task<IReadOnlyList<BadgeResponseDto>> GetAllBadgesAsync()
    {
        var badgesByName = await EnsureDefaultBadgesAsync();
        return badgesByName.Values
            .OrderBy(b => b.Id)
            .Select(b => b.ToDto())
            .ToArray();
    }

    public async Task<IReadOnlyList<DriverBadgeResponseDto>> GetMyBadgesAsync(int currentDriverId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(currentDriverId);

        var awards = await driverBadgeRepository.GetByDriverIdAsync(currentDriverId);
        return awards.Select(a => a.ToDto()).ToArray();
    }

    public async Task<IReadOnlyList<DriverBadgeResponseDto>> GetDriverBadgesAsync(
        int targetDriverId,
        int requesterUserId,
        string requesterRole)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetDriverId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requesterUserId);

        if (string.Equals(requesterRole, UserRoles.Driver, StringComparison.OrdinalIgnoreCase))
        {
            if (requesterUserId != targetDriverId)
                throw new ForbiddenException("You can only view your own badges.");
        }
        else if (!string.Equals(requesterRole, UserRoles.Admin, StringComparison.OrdinalIgnoreCase) &&
                 !string.Equals(requesterRole, UserRoles.SafetyManger, StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException("You are not authorized to view driver badges.");
        }

        var driver = await userRepository.GetUserByIdAsync(targetDriverId)
            ?? throw new NotFoundException($"Driver with id {targetDriverId} was not found.");

        if (driver.Role is not null &&
            !string.IsNullOrWhiteSpace(driver.Role.Name) &&
            !string.Equals(driver.Role.Name, UserRoles.Driver, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotFoundException($"Driver with id {targetDriverId} was not found.");
        }

        var awards = await driverBadgeRepository.GetByDriverIdAsync(targetDriverId);
        return awards.Select(a => a.ToDto(driver.FullName)).ToArray();
    }

    public async Task<IReadOnlyList<DriverBadgeResponseDto>> EvaluateAndAwardBadgesAsync()
    {
        var badgesByName = await EnsureDefaultBadgesAsync();
        var smoothDriverBadge = badgesByName[BadgeNames.SmoothDriver];
        var cleanMonthBadge = badgesByName[BadgeNames.CleanMonth];
        var mostImprovedBadge = badgesByName[BadgeNames.MostImproved];

        var drivers = await userRepository.GetUsersByRoleAsync(UserRoles.Driver);
        var activeDrivers = drivers
            .Where(d => d.IsActive && d.Status == UserStatus.Active)
            .OrderBy(d => d.Id)
            .ToList();

        if (activeDrivers.Count == 0)
            return [];

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var todayUtc = ToUtcDate(nowUtc);
        var weeklyPeriod = FormatIsoWeekPeriod(todayUtc);
        var monthlyPeriod = todayUtc.ToString("yyyy-MM", CultureInfo.InvariantCulture);

        var sevenDaysAgoUtc = nowUtc.AddDays(-SmoothDriverWindowDays);
        var thirtyDaysAgoUtc = nowUtc.AddDays(-CleanMonthWindowDays);
        var cleanMonthStartDateUtc = todayUtc.AddDays(-(CleanMonthWindowDays - 1));
        var currentMonthStartDateUtc = new DateTime(todayUtc.Year, todayUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var historyQueryStartUtc = currentMonthStartDateUtc < cleanMonthStartDateUtc
            ? currentMonthStartDateUtc
            : cleanMonthStartDateUtc;

        var histories = await scoreHistoryRepository.GetByDateRangeAsync(historyQueryStartUtc, todayUtc);
        var historiesByDriver = histories
            .GroupBy(h => h.DriverId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var newlyAwarded = new List<DriverBadgeResponseDto>();

        // 1. Smooth Driver & 2. Clean Month (per-driver eligibility)
        foreach (var driver in activeDrivers)
        {
            if (await IsEligibleForSmoothDriverAsync(driver, sevenDaysAgoUtc, nowUtc))
            {
                var awarded = await TryAwardBadgeAsync(driver, smoothDriverBadge, weeklyPeriod, nowUtc);
                if (awarded is not null)
                    newlyAwarded.Add(awarded);
            }

            historiesByDriver.TryGetValue(driver.Id, out var driverHistories);
            if (await IsEligibleForCleanMonthAsync(
                    driver,
                    driverHistories ?? [],
                    cleanMonthStartDateUtc,
                    todayUtc,
                    thirtyDaysAgoUtc,
                    nowUtc))
            {
                var awarded = await TryAwardBadgeAsync(driver, cleanMonthBadge, monthlyPeriod, nowUtc);
                if (awarded is not null)
                    newlyAwarded.Add(awarded);
            }
        }

        // 3. Most Improved (fleet-wide top positive gain in current UTC month)
        var mostImprovedDriver = FindMostImprovedDriver(
            activeDrivers,
            historiesByDriver,
            currentMonthStartDateUtc,
            todayUtc);

        if (mostImprovedDriver is not null)
        {
            var awarded = await TryAwardBadgeAsync(mostImprovedDriver, mostImprovedBadge, monthlyPeriod, nowUtc);
            if (awarded is not null)
                newlyAwarded.Add(awarded);
        }

        return newlyAwarded;
    }

    public static string FormatIsoWeekPeriod(DateTime utcDate)
    {
        var normalized = ToUtcDate(utcDate);
        var isoYear = ISOWeek.GetYear(normalized);
        var isoWeek = ISOWeek.GetWeekOfYear(normalized);
        return $"{isoYear:D4}-W{isoWeek:D2}";
    }

    private async Task<bool> IsEligibleForSmoothDriverAsync(
        User driver,
        DateTime fromUtc,
        DateTime toUtc)
    {
        var completedTrips = await tripRepository.GetCompletedTripsForDriverAsync(
            driver.Id,
            fromUtc,
            toUtc);

        var hasQualifyingTrip = completedTrips.Any(t =>
            t.Status == TripStatus.Completed &&
            t.DistanceKm > 0 &&
            (!t.EndedAt.HasValue || (t.EndedAt.Value >= fromUtc && t.EndedAt.Value <= toUtc)));

        if (!hasQualifyingTrip)
            return false;

        var events = await drivingEventRepository.GetByFilterAsync(
            fromUtc,
            toUtc,
            driverId: driver.Id,
            severity: null,
            includeDismissed: false);

        var hasHarshBraking = events.Any(e =>
            e.Type == EventType.HarshBraking &&
            e.ReviewStatus != EventReviewStatus.Dismissed);

        return !hasHarshBraking;
    }

    private async Task<bool> IsEligibleForCleanMonthAsync(
        User driver,
        List<DriverScoreHistory> driverHistories,
        DateTime fromDateUtc,
        DateTime toDateUtc,
        DateTime tripsFromUtc,
        DateTime tripsToUtc)
    {
        var validWindowHistories = driverHistories
            .Where(h =>
            {
                var entryDate = ToUtcDate(h.Date);
                return entryDate >= fromDateUtc &&
                       entryDate <= toDateUtc &&
                       h.RiskLevel != RiskLevel.NoData;
            })
            .ToList();

        if (validWindowHistories.Count == 0)
            return false;

        var distinctScoredDays = validWindowHistories
            .Select(h => ToUtcDate(h.Date))
            .Distinct()
            .Count();

        var hasThirtyDaysTenure = !driver.JoinedAt.HasValue ||
                                  ToUtcDate(driver.JoinedAt.Value) <= fromDateUtc;

        if (!hasThirtyDaysTenure && distinctScoredDays < CleanMonthWindowDays)
            return false;

        if (validWindowHistories.Any(h => h.Score < CleanMonthMinimumScore))
            return false;

        var completedTrips = await tripRepository.GetCompletedTripsForDriverAsync(
            driver.Id,
            tripsFromUtc,
            tripsToUtc);

        return completedTrips.Any(t =>
            t.Status == TripStatus.Completed &&
            t.DistanceKm > 0 &&
            (!t.EndedAt.HasValue || (t.EndedAt.Value >= tripsFromUtc && t.EndedAt.Value <= tripsToUtc)));
    }

    private static User? FindMostImprovedDriver(
        List<User> activeDrivers,
        Dictionary<int, List<DriverScoreHistory>> historiesByDriver,
        DateTime monthStartDateUtc,
        DateTime todayUtc)
    {
        User? bestDriver = null;
        decimal bestGain = 0m;
        decimal bestLatestScore = decimal.MinValue;

        foreach (var driver in activeDrivers)
        {
            if (!historiesByDriver.TryGetValue(driver.Id, out var driverHistories))
                continue;

            var dailySnapshots = driverHistories
                .Where(h =>
                {
                    var entryDate = ToUtcDate(h.Date);
                    return entryDate >= monthStartDateUtc &&
                           entryDate <= todayUtc &&
                           h.RiskLevel != RiskLevel.NoData;
                })
                .GroupBy(h => ToUtcDate(h.Date))
                .OrderBy(g => g.Key)
                .Select(g => g.OrderBy(h => h.Id).Last())
                .ToList();

            if (dailySnapshots.Count < 2)
                continue;

            var earliestScore = dailySnapshots[0].Score;
            var latestScore = dailySnapshots[^1].Score;
            var gain = latestScore - earliestScore;

            if (gain <= 0m)
                continue;

            var isBetter = bestDriver is null ||
                           gain > bestGain ||
                           (gain == bestGain && latestScore > bestLatestScore) ||
                           (gain == bestGain && latestScore == bestLatestScore && driver.Id < bestDriver.Id);

            if (isBetter)
            {
                bestDriver = driver;
                bestGain = gain;
                bestLatestScore = latestScore;
            }
        }

        return bestDriver;
    }

    private async Task<DriverBadgeResponseDto?> TryAwardBadgeAsync(
        User driver,
        Badge badge,
        string awardPeriod,
        DateTime earnedAtUtc)
    {
        if (await driverBadgeRepository.ExistsAsync(driver.Id, badge.Id, awardPeriod))
            return null;

        DriverBadge saved;
        try
        {
            saved = await driverBadgeRepository.AddAsync(new DriverBadge
            {
                DriverId = driver.Id,
                BadgeId = badge.Id,
                AwardPeriod = awardPeriod,
                EarnedAt = earnedAtUtc
            });
        }
        catch (DbUpdateException ex)
        {
            logger?.LogWarning(
                ex,
                "Duplicate badge award prevented by database constraint for driver {DriverId}, badge {BadgeId}, period {AwardPeriod}.",
                driver.Id,
                badge.Id,
                awardPeriod);
            return null;
        }

        var title = $"New badge earned: {badge.Name}";
        var message =
            $"Congratulations {driver.FullName}! You earned the \"{badge.Name}\" badge ({awardPeriod}). {badge.Description}";

        try
        {
            await notificationService.CreateAsync(
                driver.Id,
                title,
                message,
                BadgeNotificationLink);
        }
        catch (Exception ex)
        {
            logger?.LogError(
                ex,
                "Failed to create notification for driver {DriverId} after awarding badge {BadgeName} ({AwardPeriod}).",
                driver.Id,
                badge.Name,
                awardPeriod);
        }

        return saved.ToDto(driver.FullName, badge);
    }

    private async Task<Dictionary<string, Badge>> EnsureDefaultBadgesAsync()
    {
        var existing = await badgeRepository.GetAllAsync();
        var map = existing.ToDictionary(b => b.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var (name, description, icon) in DefaultBadges)
        {
            if (map.ContainsKey(name))
                continue;

            try
            {
                var created = await badgeRepository.AddAsync(new Badge
                {
                    Name = name,
                    Description = description,
                    Icon = icon
                });
                map[name] = created;
            }
            catch (DbUpdateException)
            {
                var loaded = await badgeRepository.GetByNameAsync(name);
                if (loaded is not null)
                    map[name] = loaded;
                else
                    throw;
            }
        }

        return map;
    }

    private static DateTime ToUtcDate(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        return DateTime.SpecifyKind(utc.Date, DateTimeKind.Utc);
    }
}
