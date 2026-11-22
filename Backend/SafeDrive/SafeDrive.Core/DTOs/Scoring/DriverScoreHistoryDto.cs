using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Scoring
{
    public class DriverScoreHistoryDto
    {
        public DateTime Date { get; set; }
        public double Score { get; set; }
        public RiskLevel RiskLevel { get; set; }
    }
}
