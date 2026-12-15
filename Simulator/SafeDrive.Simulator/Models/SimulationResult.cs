using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Enums;
using SafeDrive.Simulator.MissionControl;

namespace SafeDrive.Simulator.Models;

public sealed record SimulationProgress(
    int TotalEvents,
    int CompletedEvents,
    int SuccessfulEventRequests,
    int FailedEventRequests,
    DateTime? LastEventOccurredAtUtc);

public sealed record SimulationRequestFailure(
    DateTime OccurredAtUtc,
    string Error);

public sealed record SimulationResult(
    DrivingScenario? Scenario,
    TripResponseDto Trip,
    int GeneratedEvents,
    int SuccessfulEventRequests,
    IReadOnlyList<SimulationRequestFailure> FailedEventRequests,
    bool WasCancelled);
