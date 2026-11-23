using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Dashboard
{
    public class EventsByTypeDto
    {
        public EventType EventType { get; set; }
        public int Count { get; set; }
    }
}
