namespace SafeDrive.Core.Entities;

using SafeDrive.Core.Enums;
using UserEntity = SafeDrive.Core.Entities.User.User;

public class DrivingEvent
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public EventType Type { get; set; }
    public SeverityLevel Severity { get; set; }
    public decimal SpeedKmh { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime OccurredAt { get; set; }
    public EventReviewStatus ReviewStatus { get; set; } = EventReviewStatus.New;
    public string? DisputeReason { get; set; }
    public string? ReviewNote { get; set; }
    public int? ReviewedById { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public Trip? Trip { get; set; }
    public UserEntity? ReviewedBy { get; set; }
}
