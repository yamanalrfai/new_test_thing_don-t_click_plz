
using SafeDrive.Core.Enums;
using SafeDrive.Simulator.Models;

namespace SafeDrive.Simulator.MissionControl;

public static class ScenarioConfiguration
{
    private static readonly TimeSpan DefaultDuration =
        TimeSpan.FromMinutes(3);

    private static readonly TimeSpan DefaultInterval =
        TimeSpan.FromSeconds(3);

    // 1. Normal Drive
    public static SimulationOptions CreateNormalDrive(
        double startLatitude,
        double startLongitude,
        int randomSeed = 42)
    {
        return CreateOptions(
            startLatitude,
            startLongitude,
            randomSeed,
            violationProbability: 0.10,
            lowSeverityProbability: 0.85,
            mediumSeverityProbability: 0.15,
            highSeverityProbability: 0.00,
            minSpeedKmh: 35,
            maxSpeedKmh: 110
        );
    }

    // 2. Heavy Traffic
    public static SimulationOptions CreateHeavyTraffic(
        double startLatitude,
        double startLongitude,
        int randomSeed = 42)
    {
        return CreateOptions(
            startLatitude,
            startLongitude,
            randomSeed,
            violationProbability: 0.35,
            lowSeverityProbability: 0.40,
            mediumSeverityProbability: 0.50,
            highSeverityProbability: 0.10,
            minSpeedKmh: 5,
            maxSpeedKmh: 45
        );
    }

    // 3. Distracted Driver
    public static SimulationOptions CreateDistractedDriver(
        double startLatitude,
        double startLongitude,
        int randomSeed = 42)
    {
        return CreateOptions(
            startLatitude,
            startLongitude,
            randomSeed,
            violationProbability: 0.55,
            lowSeverityProbability: 0.10,
            mediumSeverityProbability: 0.50,
            highSeverityProbability: 0.40,
            minSpeedKmh: 40,
            maxSpeedKmh: 120
        );
    }

    // 4. Clean Drive
    public static SimulationOptions CreateCleanDrive(
        double startLatitude,
        double startLongitude,
        int randomSeed = 42)
    {
        return CreateOptions(
            startLatitude,
            startLongitude,
            randomSeed,
            violationProbability: 0.00,
            lowSeverityProbability: 1.00,
            mediumSeverityProbability: 0.00,
            highSeverityProbability: 0.00,
            minSpeedKmh: 35,
            maxSpeedKmh: 85
        );
    }

    // Shared configuration for all scenarios
    private static SimulationOptions CreateOptions(
        double startLatitude,
        double startLongitude,
        int randomSeed,
        double violationProbability,
        double lowSeverityProbability,
        double mediumSeverityProbability,
        double highSeverityProbability,
        double minSpeedKmh,
        double maxSpeedKmh)
    {
        return new SimulationOptions(
            StartedAtUtc: DateTime.UtcNow,
            Duration: DefaultDuration,
            EventCheckInterval: DefaultInterval,
            StartLatitude: startLatitude,
            StartLongitude: startLongitude,
            RandomSeed: randomSeed,
            ViolationProbability: violationProbability,
            LowSeverityProbability: lowSeverityProbability,
            MediumSeverityProbability: mediumSeverityProbability,
            HighSeverityProbability: highSeverityProbability,
            MinSpeedKmh: minSpeedKmh,
            MaxSpeedKmh: maxSpeedKmh,
            EventTypeWeights: CreateEventWeights()
        );
    }

    // Equal weights for all defined event types
    private static IReadOnlyDictionary<EventType, double>
        CreateEventWeights()
    {
        return Enum.GetValues<EventType>()
            .Distinct()
            .ToDictionary(
                eventType => eventType,
                eventType => 1.0
            );
    }
}
