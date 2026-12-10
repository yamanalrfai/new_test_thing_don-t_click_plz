using SafeDrive.Core.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.WeeklyScorecards
{
    public record WeeklyScorecardDto(
     int DriverId,
     string DriverName,
     string Email,
     decimal? CurrentScore,
     RiskLevel RiskLevel,
     DateTime WeekStartUtc,
     DateTime WeekEndUtc,
     List<WeeklyEventTypeCountDto> TopEventTypes
 );
}
