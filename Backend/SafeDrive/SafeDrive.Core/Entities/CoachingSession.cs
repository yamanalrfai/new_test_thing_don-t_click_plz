using SafeDrive.Core.Enums;
using User = SafeDrive.Core.Entities.User.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Entities;

public class CoachingSession
{
    public int Id { get; set; }
public int DriverId { get; set; }

public global::SafeDrive.Core.Entities.User.User Driver
    { get; set; } = null!;

public int ManagerId { get; set; }

public global::SafeDrive.Core.Entities.User.User Manager
    { get; set; } = null!;
    public DateTime ScheduledAt { get; set; }

    public string Topic { get; set; } = string.Empty;

    public CoachingStatus Status { get; set; }
        = CoachingStatus.Scheduled;

    public string? Notes { get; set; }

    public ICollection<CoachingSessionEvent>
        CoachingSessionEvents
    { get; set; }
            = new List<CoachingSessionEvent>();
}
