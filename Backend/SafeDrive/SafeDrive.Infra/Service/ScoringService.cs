using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service
{
    public class ScoringService(ITripRepository tripRepo) : IScoringService
    {

        public async Task<decimal?> CalculateDriverScoreAsync(int driverId)
        {
            var utcNow = DateTime.UtcNow;

            var trips = await tripRepo
                .GetCompletedTripsForDriverAsync(
                    driverId,
                    utcNow.AddDays(-30),
                    utcNow);

            return DriverScoreCalculator.Calculate(
                trips,
                utcNow);
        }


        public Task<decimal> CalculateTripScoreAsync(int tripId)
        {
            throw new NotImplementedException();
        }

        public Task FlagHighRiskDriversAsync()
        {
            throw new NotImplementedException();
        }

        public Task RecalculateAllDriversAsync()
        {
            throw new NotImplementedException();
        }

        public Task RecalculateDriverAsync(int driverId)
        {
            throw new NotImplementedException();
        }

        public Task RecalculateTripAndDriverAsync(int tripId)
        {
            throw new NotImplementedException();
        }
    }


    internal static class DriverScoreCalculator
    {
        public static decimal? Calculate(
            IEnumerable<SafeDrive.Core.Entities.Trip> trips,
            DateTime utcNow)
        {
            ArgumentNullException.ThrowIfNull(trips);

            DateTime fromUtc = utcNow.AddDays(-30);

            decimal totalDistance = 0m;
            decimal weightedScore = 0m;

            foreach (var trip in trips)
            {
                if (trip.Status !=
                    SafeDrive.Core.Enums.TripStatus.Completed)
                    continue;

                if (!trip.EndedAt.HasValue ||
                    trip.EndedAt.Value < fromUtc ||
                    trip.EndedAt.Value > utcNow)
                    continue;

                if (trip.DistanceKm <= 0)
                    continue;

                totalDistance += trip.DistanceKm;

                weightedScore +=
                    trip.Score * trip.DistanceKm;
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