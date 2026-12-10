using SafeDrive.Core.DTOs.WeeklyScorecards;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Service
{
    public interface IWeeklyScorecardService
    {
        Task<List<WeeklyScorecardDto>> GetWeeklyScorecardsAsync(
            DateTime fromUtc,
            DateTime toUtc);
    }
}
