using SafeDrive.Core.Enums;

namespace SafeDrive.Core.Entities
{
    public class DriverScoreHistory
    {
        public int Id { get; set; }

        // Foreign key to User (the driver). Plain int, so it compiles without the User class.
        public int DriverId { get; set; }

        public DateTime Date { get; set; }
        public double Score { get; set; }
        public RiskLevel RiskLevel { get; set; }

        // TODO(#5): add the navigation property once User.cs is merged into main:
        // public User Driver { get; set; } = null!;
    }
}
