using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Dashboard
{
    public class EventsByTypeDto
    {
        // TODO(#5): change to the DrivingEventType enum once the Events owner merges it.
        public string EventType { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
