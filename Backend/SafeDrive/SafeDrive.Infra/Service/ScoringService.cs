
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
        IScoreHistoryRepository? scoreHistoryRepo = null) : IScoringService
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

        public Task FlagHighRiskDriversAsync()
        {
            throw new NotImplementedException();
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
