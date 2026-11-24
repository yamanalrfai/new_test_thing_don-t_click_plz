using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service
{
    public class ScoringService : IScoringService
    {
        public Task<decimal?> CalculateDriverScoreAsync(int driverId)
        {
            throw new NotImplementedException();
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
}
