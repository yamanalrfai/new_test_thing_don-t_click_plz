using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Repository;

public interface IDashboardKpiRepository
{
    Task<int> CountActiveDriversAsync(
        DateTime fromUtc,
        DateTime toUtc);

    Task<decimal> GetFleetAverageScoreAsync(
            DateTime fromUtc,
            DateTime toUtc);

    Task<int> CountHighRiskDriversAsync();


    Task<int> CountEventsThisWeekAsync(
    DateTime weekStartUtc,
    DateTime toUtc);
}

