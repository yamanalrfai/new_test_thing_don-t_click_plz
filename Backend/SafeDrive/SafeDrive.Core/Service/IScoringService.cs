using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Service
{
    public interface IScoringService
    {
        Task<decimal> CalculateTripScoreAsync(
        int tripId);

        Task<decimal?> CalculateDriverScoreAsync(
            int driverId);

        Task RecalculateTripAndDriverAsync(
            int tripId);

        Task RecalculateDriverAsync(
            int driverId);

        Task RecalculateAllDriversAsync();

        Task FlagHighRiskDriversAsync();
    }
}
