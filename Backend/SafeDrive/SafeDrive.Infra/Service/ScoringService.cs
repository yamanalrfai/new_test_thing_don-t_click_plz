using Microsoft.Extensions.Logging;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service
{
    public class ScoringService(ITripRepository tripRepo , IDrivingEventRepository drivingEventsReop) : IScoringService
    {
        public Task<decimal?> CalculateDriverScoreAsync(int driverId)
        {
            throw new NotImplementedException();
        }

        public async Task<decimal> CalculateTripScoreAsync(int tripId)
        {
            var penalties = await tripRepo.GetActivePenaltyMapAsync();
            decimal totalPenalties = 0;

            IEnumerable<DrivingEvent> drivingEvents =(await drivingEventsReop.GetByTripIdAsync(tripId));
            var trip = await tripRepo.GetByIdWithDetailsAsync(tripId) ??
                throw new NotFoundException($"A trip With id : {tripId} not Found");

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
}
