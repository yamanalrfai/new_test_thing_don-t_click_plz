
using SafeDrive.Simulator.Models;

namespace SafeDrive.API.MissionControl;

public sealed record StartSimulationRequest(
    string? Scenario,
    int VehicleId
);

public sealed record SimulationStatusResponse(
    Guid Id,
    string Scenario,
    int VehicleId,
    string Status,
    int ProgressPercent,
    SimulationProgress? Progress,
    SimulationResult? Result,
    string? Error,
    DateTime QueuedAtUtc,
    DateTime? StartedAtUtc,
    DateTime? FinishedAtUtc
);
