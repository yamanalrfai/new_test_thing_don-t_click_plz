
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Core.Entities.User;

namespace SafeDrive.Infra.Service
{
    public class ScoringService(
        ITripRepository tripRepo,
        IDrivingEventRepository drivingEventsRepo,
        IUserRepository userRepo,
        IScoreHistoryRepository? scoreHistoryRepo = null,
        INotificationRepository? notificationRepo = null) : IScoringService
    {
        public async Task<decimal?> CalculateDriverScoreAsync(int driverId)
        {
            var utcNow = DateTime.UtcNow;

            var trips = await tripRepo.GetCompletedTripsForDriverAsync(
                driverId,
                utcNow.AddDays(-30),
                utcNow);

            return DriverScoreCalculator.Calculate(trips, utcNow);
        }

        public async Task<decimal> CalculateTripScoreAsync(int tripId)
        {
            var penalties = await tripRepo.GetActivePenaltyMapAsync();

            decimal totalPenalties = 0;

            var drivingEvents = await drivingEventsRepo.GetByTripIdAsync(tripId);

            var trip = await tripRepo.GetByIdWithDetailsAsync(tripId)
                ?? throw new NotFoundException(
                    $"A trip with id: {tripId} was not found.");

            foreach (var ev in drivingEvents)
            {
                if (ev.ReviewStatus == EventReviewStatus.Dismissed)
                    continue;

                if (penalties.TryGetValue(ev.Type, out var basePenalty))
                {
                    int multiplier = ev.Severity switch
                    {
                        SeverityLevel.Low => 1,
                        SeverityLevel.Medium => 2,
                        SeverityLevel.High => 3,
                        _ => 1
                    };

                    totalPenalties += basePenalty * multiplier;
                }
            }

            trip.Score = Math.Clamp(100m - totalPenalties, 0m, 100m);

            await tripRepo.UpdateAsync(trip);

            return trip.Score;
        }

        public async Task FlagHighRiskDriversAsync()
        {
            if (notificationRepo is null || scoreHistoryRepo is null)
                throw new InvalidOperationException(
                    "Score history and notification repositories are required.");

            var now = DateTime.UtcNow;
            var today = DateTime.SpecifyKind(now.Date, DateTimeKind.Utc);

            // Compare the current level with the most recent historical
            // observation before today. Existing High-risk drivers are not
            // treated as newly High-risk.
            var histories = await scoreHistoryRepo.GetByDateRangeAsync(
                today.AddDays(-30),
                today.AddTicks(-1));

            var previousLevels = histories
                .GroupBy(h => h.DriverId)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(h => h.Date)
                          .First().RiskLevel);

            var drivers = await userRepo.GetUsersByRoleAsync(UserRoles.Driver);

            var newlyHighRisk = drivers
                .Where(d =>
                    d.IsActive &&
                    d.RiskLevel == RiskLevel.High &&
                    previousLevels.TryGetValue(d.Id, out var previous) &&
                    previous != RiskLevel.High)
                .ToList();

            if (newlyHighRisk.Count == 0)
                return;

            var managers = await userRepo.GetUsersByRoleAsync(
     UserRoles.SafetyManger);

            var admins = await userRepo.GetUsersByRoleAsync(
                UserRoles.Admin);

            var recipients = managers
                .Concat(admins)
                .Where(user => user.IsActive)
                .DistinctBy(user => user.Id);

            foreach (var manager in recipients)
            {
                var existing = await notificationRepo.GetByUserIdAsync(
                    manager.Id, false);

                foreach (var driver in newlyHighRisk)
                {
                    var link = $"/drivers/{driver.Id}";

                    var alreadyNotified = existing.Any(n =>
                        n.Title == "Driver became High risk" &&
                        n.Link == link &&
                        n.CreatedAt >= today);

                    if (alreadyNotified)
                        continue;

                    await notificationRepo.CreateAsync(
                        SafeDrive.Core.Mappings.NotificationMappings.ToEntity(
                            manager.Id,
                            "Driver became High risk",
                            $"{driver.FullName} became High risk " +
                            $"(score {driver.CurrentScore:0.##}).",
                            link));
                }
            }
        }

        public async Task RecalculateDriverAsync(int driverId)
        {
            var score = await CalculateDriverScoreAsync(driverId);
            var riskLevel = score is null
                ? RiskLevel.NoData
                : score >= 80m
                    ? RiskLevel.Low
                    : score >= 60m
                        ? RiskLevel.Medium
                        : RiskLevel.High;

            // FR-24: the previous risk level is needed to tell if the driver just became High risk.
            var driver = notificationRepo is null ? null : await userRepo.GetUserByIdAsync(driverId);
            var previousRisk = driver?.RiskLevel;

            await userRepo.UpdateScoreAndRiskLevelAsync(driverId, score, riskLevel);

            if (scoreHistoryRepo is not null)
            {
                var todayUtc = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
                var history = await scoreHistoryRepo.GetByDriverAndDateAsync(driverId, todayUtc);

                if (history is null)
                {
                    await scoreHistoryRepo.AddAsync(new DriverScoreHistory
                    {
                        DriverId = driverId,
                        Date = todayUtc,
                        Score = score ?? 0m,
                        RiskLevel = riskLevel
                    });
                }
                else
                {
                    history.Score = score ?? 0m;
                    history.RiskLevel = riskLevel;
                    await scoreHistoryRepo.UpdateAsync(history);
                }
            }

            if (driver is not null && riskLevel == RiskLevel.High && previousRisk != RiskLevel.High)
                await NotifyManagersDriverBecameHighRiskAsync(driver.Id, driver.FullName, score);
        }

        // FR-24: tell every active Safety Manager. Saving through INotificationRepository also
        // queues the notification email (see NotificationRepository.CreateAsync).
        private async Task NotifyManagersDriverBecameHighRiskAsync(
            int driverId, string driverName, decimal? score)
        {
            var managers = await userRepo.GetUsersByRoleAsync(
    UserRoles.SafetyManger);

            var admins = await userRepo.GetUsersByRoleAsync(
                UserRoles.Admin);

            var recipients = managers
                .Concat(admins)
                .Where(user => user.IsActive)
                .DistinctBy(user => user.Id);

            foreach (var manager in recipients)
            {
                await notificationRepo!.CreateAsync(
                    SafeDrive.Core.Mappings.NotificationMappings.ToEntity(
                        manager.Id,
                        "Driver became High risk",
                        $"{driverName} is now High risk (score {score:0.##}).",
                        $"/drivers/{driverId}"));
            }
        }

        public async Task RecalculateAllDriversAsync()
        {
            var drivers = await userRepo.GetUsersByRoleAsync(UserRoles.Driver);

            foreach (var driver in drivers)
                await RecalculateDriverAsync(driver.Id);
        }

        public async Task RecalculateTripAndDriverAsync(int tripId)
        {
            var trip = await tripRepo.GetByIdWithDriverAsync(tripId)
                ?? throw new NotFoundException($"A trip with id: {tripId} was not found.");

            await CalculateTripScoreAsync(tripId);
            await RecalculateDriverAsync(trip.DriverId);
        }
    }

    internal static class DriverScoreCalculator
    {
        public static decimal? Calculate(
            IEnumerable<Trip> trips,
            DateTime utcNow)
        {
            ArgumentNullException.ThrowIfNull(trips);

            DateTime fromUtc = utcNow.AddDays(-30);

            decimal totalDistance = 0m;
            decimal weightedScore = 0m;

            foreach (var trip in trips)
            {
                if (trip.Status != TripStatus.Completed)
                    continue;

                if (!trip.EndedAt.HasValue ||
                    trip.EndedAt.Value < fromUtc ||
                    trip.EndedAt.Value > utcNow)
                    continue;

                if (trip.DistanceKm <= 0)
                    continue;

                totalDistance += trip.DistanceKm;
                weightedScore += trip.Score * trip.DistanceKm;
            }

            if (totalDistance == 0)
                return null;

            return Math.Round(
                weightedScore / totalDistance,
                2,
                MidpointRounding.AwayFromZero);
        }
    }
}
