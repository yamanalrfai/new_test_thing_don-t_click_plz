using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Dashboard
{
    public class AdminDashboardDto
    {
        // 4 KPI cards (FR-25)
        public int ActiveDrivers { get; set; }
        public decimal FleetAverageScore { get; set; }
        public int HighRiskDrivers { get; set; }
        public int EventsThisWeek { get; set; }

        // Charts (FR-26)
        public List<FleetScoreHistoryDto> FleetScoreHistory { get; set; } = new();
        public List<EventsByTypeDto> EventsByType { get; set; } = new();
    }
}
