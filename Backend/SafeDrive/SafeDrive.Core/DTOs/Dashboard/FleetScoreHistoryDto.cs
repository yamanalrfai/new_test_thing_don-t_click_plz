using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Dashboard
{
    public class FleetScoreHistoryDto
    {
        public DateTime WeekStart { get; set; }
        public decimal AverageScore { get; set; }
    }
}
