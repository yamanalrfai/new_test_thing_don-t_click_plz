using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
namespace SafeDrive.Core.Entities
{
    public class ScoreRule
    {
          public int Id { get; set; }
            public DrivingEventType EventType { get; set; }
            public int PenaltyPoints { get; set; }
            public bool IsActive { get; set; } = true;
        
    }
}