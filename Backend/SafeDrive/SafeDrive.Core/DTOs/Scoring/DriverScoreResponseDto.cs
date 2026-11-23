using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Scoring
{
    public class DriverScoreResponseDto
    {
        public int DriverId { get; set; }
        public string DriverName { get; set; } = string.Empty;

        // Null when the driver has no trips in the last 30 days (RiskLevel = NoData).
        public decimal? Score { get; set; }
        public RiskLevel RiskLevel { get; set; }

        public int TripsCount { get; set; }
        public double TotalDistanceKm { get; set; }
    }
}
