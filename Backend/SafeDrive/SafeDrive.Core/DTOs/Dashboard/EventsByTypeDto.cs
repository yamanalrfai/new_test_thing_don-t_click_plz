using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Dashboard;

public record EventsByTypeDto(
    EventType EventType,
    int Count
);
