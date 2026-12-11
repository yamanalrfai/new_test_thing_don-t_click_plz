using SafeDrive.Core.Enums;

namespace SafeDrive.Simulator.Models;

public record SimulationOptions(
    DateTime StartedAtUtc,
    TimeSpan Duration,
    TimeSpan EventCheckInterval,
    double StartLatitude,
    double StartLongitude,
    int RandomSeed,
    double ViolationProbability,
    double LowSeverityProbability,
    double MediumSeverityProbability,
    double HighSeverityProbability,
    double MinSpeedKmh,
    double MaxSpeedKmh,
    IReadOnlyDictionary<EventType, double> EventTypeWeights
);