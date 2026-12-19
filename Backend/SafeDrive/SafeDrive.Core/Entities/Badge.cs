namespace SafeDrive.Core.Entities;

public class Badge
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;

    public ICollection<DriverBadge> DriverBadges { get; set; } = new List<DriverBadge>();
}
