namespace SafeDrive.Core.DTOs.Scoring
{
    public class ScoreStatisticsDto
    {
        public double AverageScore { get; set; }
        public double HighestScore { get; set; }
        public double LowestScore { get; set; }

        public int LowRiskCount { get; set; }
        public int MediumRiskCount { get; set; }
        public int HighRiskCount { get; set; }
        public int NoDataCount { get; set; }
    }
}
