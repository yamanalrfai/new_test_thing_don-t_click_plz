using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Dashboard;

public record AdminDashboardDto(
    int ActiveDrivers,
    decimal FleetAverageScore,
    int HighRiskDrivers,
    int EventsThisWeek,
    List<FleetScoreHistoryDto> FleetScoreHistory,
    List<EventsByTypeDto> EventsByType
);
