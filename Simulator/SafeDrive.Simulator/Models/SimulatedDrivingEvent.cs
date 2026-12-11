using SafeDrive.Core.Enums;

namespace SafeDrive.Simulator.Models;

public record SimulatedDrivingEvent(
    EventType Type,
    SeverityLevel Severity,
    double SpeedKmh,
    double Latitude,
    double Longitude,
    DateTime OccurredAt
);