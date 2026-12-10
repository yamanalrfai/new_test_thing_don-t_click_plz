using SafeDrive.Core.DTOs.WeeklyScorecards;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Repository
{
    public interface IWeeklyScorecardRepository
    {
        Task<List<User>> GetActiveDriversAsync();

        Task<List<DrivingEvent>> GetWeeklyEventsAsync(
            DateTime fromUtc,
            DateTime toUtc);
    }
}
