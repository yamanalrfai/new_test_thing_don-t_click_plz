namespace SafeDrive.Core.Entities
{
    public class CoachingSessionEvent
    {
        public int CoachingSessionId { get; set; }
        public CoachingSession CoachingSession { get; set; } = null!;

        public int DrivingEventId { get; set; }
        public DrivingEvent DrivingEvent { get; set; } = null!;
    }
}
