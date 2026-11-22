using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Scoring
{
    public class RiskLevelResponseDto
    {
        public int DriverId { get; set; }
        public double? Score { get; set; }
        public RiskLevel RiskLevel { get; set; }
    }
}
