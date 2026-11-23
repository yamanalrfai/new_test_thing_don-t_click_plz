
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Dashboard
{
    public class DriverScorecardDto
    {
        public int DriverId { get; set; }
        public string DriverName { get; set; } = string.Empty;

        public decimal? CurrentScore { get; set; }
        public RiskLevel RiskLevel { get; set; }

        // Score per week, last 8 weeks (Date = start of the week).
        public List<DriverScoreHistoryDto> WeeklyScores { get; set; } = new();
        public List<EventsByTypeDto> EventsByType { get; set; } = new();
    }
}
