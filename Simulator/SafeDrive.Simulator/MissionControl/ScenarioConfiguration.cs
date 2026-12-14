using SafeDrive.Core.Enums;
using SafeDrive.Simulator.Behaviors;
using SafeDrive.Simulator.Models;

namespace SafeDrive.Simulator.MissionControl;

public enum DrivingScenario
{
    Safe,
    Risky,
    Clean
}

public static class ScenarioConfiguration
{
    private static readonly IReadOnlyDictionary<EventType, double> DefaultEventWeights =
        Enum.GetValues<EventType>()
            .ToDictionary(eventType => eventType, _ => 1.0);

    public static SimulationOptions CreateOptions(
        DrivingScenario scenario,
        double startLatitude,
        double startLongitude,
        int randomSeed,
        DateTime? startedAtUtc = null,
        TimeSpan? duration = null,
        TimeSpan? eventCheckInterval = null)
    {
        var profile = GetProfile(scenario);

        return new SimulationOptions(
            startedAtUtc ?? DateTime.UtcNow,
            duration ?? TimeSpan.FromMinutes(3),
            eventCheckInterval ?? TimeSpan.FromSeconds(3),
            startLatitude,
            startLongitude,
            randomSeed,
            profile.ViolationProbability,
            profile.LowSeverityProbability,
            profile.MediumSeverityProbability,
            profile.HighSeverityProbability,
            profile.MinSpeedKmh,
            profile.MaxSpeedKmh,
            DefaultEventWeights);
    }

    public static SimulationOptions ApplyProfile(
        DrivingScenario scenario,
        SimulationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var profile = GetProfile(scenario);

        return options with
        {
            ViolationProbability = profile.ViolationProbability,
            LowSeverityProbability = profile.LowSeverityProbability,
            MediumSeverityProbability = profile.MediumSeverityProbability,
            HighSeverityProbability = profile.HighSeverityProbability,
            MinSpeedKmh = profile.MinSpeedKmh,
            MaxSpeedKmh = profile.MaxSpeedKmh
        };
    }

    public static IDrivingBehavior CreateBehavior(DrivingScenario scenario) =>
        scenario switch
        {
            DrivingScenario.Safe or DrivingScenario.Clean => new SafeDrivingBehavior(),
            DrivingScenario.Risky => new RiskyDrivingBehavior(),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown driving scenario.")
        };

    private static ScenarioProfile GetProfile(DrivingScenario scenario) =>
        scenario switch
        {
            DrivingScenario.Safe => new(0.10, 0.85, 0.15, 0, 35, 110),
            DrivingScenario.Risky => new(0.50, 0.05, 0.55, 0.40, 40, 150),
            DrivingScenario.Clean => new(0, 1, 0, 0, 35, 85),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown driving scenario.")
        };

    private sealed record ScenarioProfile(
        double ViolationProbability,
        double LowSeverityProbability,
        double MediumSeverityProbability,
        double HighSeverityProbability,
        double MinSpeedKmh,
        double MaxSpeedKmh);
}
