using SafeDrive.Core.Enums;

namespace SafeDrive.Core.Entities
{
    public class DriverScoreHistory
    {
        public int Id { get; set; }

        public int DriverId { get; set; }
        public DateTime Date { get; set; }
        public decimal Score { get; set; }
        public RiskLevel RiskLevel { get; set; }
        public global::SafeDrive.Core.Entities.User.User Driver
        { get; set; } = null!;
    }
}
