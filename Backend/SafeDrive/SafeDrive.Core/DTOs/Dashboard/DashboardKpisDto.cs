using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Dashboard
{
    public record DashboardKpisDto(
        int ActiveDrivers,
        decimal FleetAverageScore,
        int HighRiskDrivers,
        int EventsThisWeek
    );
}
