namespace SafeDrive.Core.DTOs.Scoring
{
    public class ScoreStatisticsDto
    {
        public decimal AverageScore { get; set; }
        public decimal HighestScore { get; set; }
        public decimal LowestScore { get; set; }

        public int LowRiskCount { get; set; }
        public int MediumRiskCount { get; set; }
        public int HighRiskCount { get; set; }
        public int NoDataCount { get; set; }
    }
}
