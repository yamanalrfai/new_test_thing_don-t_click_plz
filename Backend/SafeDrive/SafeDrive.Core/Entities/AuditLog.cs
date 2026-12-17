using UserEntity = SafeDrive.Core.Entities.User.User;

namespace SafeDrive.Core.Entities;

public class AuditLog
{
    public int Id { get; set; }

    // The user who performed the action. Null when no authenticated user was available.
    public int? UserId { get; set; }
    public UserEntity? User { get; set; }

    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string Details { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
