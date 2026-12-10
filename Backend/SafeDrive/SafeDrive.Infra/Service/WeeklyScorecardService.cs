using SafeDrive.Core.DTOs.WeeklyScorecards;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service
{

    public class WeeklyScorecardService(
        IWeeklyScorecardRepository repository)
        : IWeeklyScorecardService
    {
        public async Task<List<WeeklyScorecardDto>> GetWeeklyScorecardsAsync(
            DateTime fromUtc,
            DateTime toUtc)
        {
            if (fromUtc >= toUtc)
                throw new ArgumentException(
                    "Week start must be before week end.");

            // 1. Get active driver accounts
            var drivers = await repository.GetActiveDriversAsync();

            // 2. Get all non-dismissed events for the week
            var events = await repository.GetWeeklyEventsAsync(
                fromUtc,
                toUtc);

            // 3. Group events by driver and event type
            var eventsByDriver = events
                .GroupBy(e => e.Trip.DriverId)
                .ToDictionary(
                    group => group.Key,
                    group => group
                        .GroupBy(e => e.Type)
                        .Select(typeGroup => new
                        {
                            EventType = typeGroup.Key,
                            Count = typeGroup.Count()
                        })
                        .OrderByDescending(x => x.Count)
                        .ThenBy(x => x.EventType)
                        .Select(x => x.EventType.ToDto(x.Count))
                        .ToList()
                );

            // 4. Map drivers to weekly scorecards
            return drivers
                .Select(driver =>
                {
                    var eventTypes = eventsByDriver.TryGetValue(
                        driver.Id,
                        out var driverEvents)
                        ? driverEvents
                        : new List<WeeklyEventTypeCountDto>();

                    return driver.ToDto(
                        fromUtc,
                        toUtc,
                        eventTypes);
                })
                .ToList();
        }
    }
}