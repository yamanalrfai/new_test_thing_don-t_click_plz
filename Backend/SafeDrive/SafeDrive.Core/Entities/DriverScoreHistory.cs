using SafeDrive.Core.Enums;
using User = SafeDrive.Core.Entities.User.User;

namespace SafeDrive.Core.Entities
{
    public class DriverScoreHistory
    {
        public int Id { get; set; }

        public int DriverId { get; set; }
        public DateTime Date { get; set; }
        public decimal Score { get; set; }
        public RiskLevel RiskLevel { get; set; }
        public User.User Driver { get; set; } = null!;
    }
}
