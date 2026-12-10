
using SafeDrive.Core.DTOs.WeeklyScorecards;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;

namespace SafeDrive.Core.Mappings;

public static class WeeklyScorecardMappings
{
    public static WeeklyScorecardDto ToDto(
        this User driver,
        DateTime fromUtc,
        DateTime toUtc,
        List<WeeklyEventTypeCountDto> eventTypes)
    {
        return new WeeklyScorecardDto(
            driver.Id,
            driver.FullName,
            driver.Email,
            driver.CurrentScore,
            driver.RiskLevel,
            fromUtc,
            toUtc,
            eventTypes
        );
    }

    public static WeeklyEventTypeCountDto ToDto(
        this EventType eventType,
        int count)
    {
        return new WeeklyEventTypeCountDto(
            eventType,
            count
        );
    }
}
