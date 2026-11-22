    namespace SafeDrive.Core.DTOs.Scoring
{
    public class TripScoreResponseDto
    {
        public int TripId { get; set; }
        public double Score { get; set; }
        public int TotalPenalties { get; set; }
    }
}
