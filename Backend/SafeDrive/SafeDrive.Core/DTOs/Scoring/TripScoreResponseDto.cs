    namespace SafeDrive.Core.DTOs.Scoring
{
    public class TripScoreResponseDto
    {
        public int TripId { get; set; }
        public decimal Score { get; set; }
        public int TotalPenalties { get; set; }
    }
}
