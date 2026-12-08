using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.DTOs;
using UserEntity = SafeDrive.Core.Entities.User.User;
namespace SafeDrive.Core.Entities
{
    public class DrivingEvent
    {
     public int Id { get; set; }

    public int TripId { get; set; }
    public Trip Trip { get; set; } = null!;

    public EventType Type { get; set; }
    public SeverityLevel Severity { get; set; }
    public double SpeedKmh { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime OccurredAt { get; set; }       
    
    public EventReviewStatus ReviewStatus { get; set; } = EventReviewStatus.New;
    public string? DisputeReason { get; set; }         
    public string? ReviewNote { get; set; }          
    public int? ReviewedById { get; set; }             
    public UserEntity? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public ICollection<CoachingSessionEvent> CoachingSessionEvents { get; set; }
            = new List<CoachingSessionEvent>();
    }
}