using UserEntity = SafeDrive.Core.Entities.User.User;

namespace SafeDrive.Core.Entities;

public class DriverBadge
{
    public int Id { get; set; }
    public int DriverId { get; set; }
    public int BadgeId { get; set; }
    public string AwardPeriod { get; set; } = string.Empty;
    public DateTime EarnedAt { get; set; }

    public UserEntity Driver { get; set; } = null!;
    public Badge Badge { get; set; } = null!;
}
