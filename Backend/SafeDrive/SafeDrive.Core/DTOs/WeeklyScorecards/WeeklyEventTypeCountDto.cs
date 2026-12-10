using SafeDrive.Core.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.WeeklyScorecards
{
    public record WeeklyEventTypeCountDto(
     EventType EventType,
     int Count
 );
}
