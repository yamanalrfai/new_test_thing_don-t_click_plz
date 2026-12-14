
using SafeDrive.Core.Enums;
﻿using SafeDrive.Core.Enums;
using SafeDrive.Simulator.Behaviors;
using SafeDrive.Simulator.Models;

namespace SafeDrive.Simulator.MissionControl;
public enum DrivingScenario
{
    Safe,
    Risky,
    Clean,
    HeavyTraffic,
    DistractedDriver
    }

public static class ScenarioConfiguration
{
        private static readonly TimeSpan DefaultDuration =
           TimeSpan.FromMinutes(3);

        private static readonly TimeSpan DefaultInterval =
            TimeSpan.FromSeconds(3);

        private static readonly IReadOnlyDictionary<EventType, double>
            DefaultEventWeights = Enum.GetValues<EventType>()
                .Distinct()
                .ToDictionary(eventType => eventType, _ => 1.0);


        // Create options for any scenario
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
             StartedAtUtc: startedAtUtc ?? DateTime.UtcNow,
            Duration: duration ?? DefaultDuration,
            EventCheckInterval: eventCheckInterval ?? DefaultInterval,
            StartLatitude: startLatitude,
            StartLongitude: startLongitude,
            RandomSeed: randomSeed,
            ViolationProbability: profile.ViolationProbability,
            LowSeverityProbability: profile.LowSeverityProbability,
            MediumSeverityProbability: profile.MediumSeverityProbability,
            HighSeverityProbability: profile.HighSeverityProbability,
            MinSpeedKmh: profile.MinSpeedKmh,
            MaxSpeedKmh: profile.MaxSpeedKmh,
            EventTypeWeights: DefaultEventWeights);
    }

    // 1. Normal Drive
    public static SimulationOptions CreateNormalDrive(
        double startLatitude,
        double startLongitude,
        int randomSeed = 42)
    {
        return CreateOptions(
            DrivingScenario.Safe,
            startLatitude,
            startLongitude,
            randomSeed);
    }

    // 2. Heavy Traffic
    public static SimulationOptions CreateHeavyTraffic(
        double startLatitude,
        double startLongitude,
        int randomSeed = 42)
    {
        return CreateOptions(
            DrivingScenario.HeavyTraffic,
            startLatitude,
            startLongitude,
            randomSeed);
    }

    // 3. Distracted Driver
    public static SimulationOptions CreateDistractedDriver(
        double startLatitude,
        double startLongitude,
        int randomSeed = 42)
    {
        return CreateOptions(
            DrivingScenario.DistractedDriver,
            startLatitude,
            startLongitude,
            randomSeed);
    }

    // 4. Clean Drive
    public static SimulationOptions CreateCleanDrive(
        double startLatitude,
        double startLongitude,
        int randomSeed = 42)
    {
        return CreateOptions(
            DrivingScenario.Clean,
            startLatitude,
            startLongitude,
            randomSeed);
    }


    // Apply scenario settings to existing options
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


    // Select the appropriate driving behavior
    public static IDrivingBehavior CreateBehavior(DrivingScenario scenario) =>
        scenario switch
        {
            DrivingScenario.Safe or DrivingScenario.Clean => new SafeDrivingBehavior(),
            DrivingScenario.Risky
                  or DrivingScenario.HeavyTraffic
                  or DrivingScenario.DistractedDriver
                  => new RiskyDrivingBehavior(),

            _ => throw new ArgumentOutOfRangeException(
                nameof(scenario),
                scenario,
                "Unknown driving scenario.")
        };

    // Driving profiles
    private static ScenarioProfile GetProfile(DrivingScenario scenario)
    {
        return scenario switch
        {
            DrivingScenario.Safe => new(0.10, 0.85, 0.15, 0, 35, 110),
            DrivingScenario.Risky => new(0.50, 0.05, 0.55, 0.40, 40, 150),
            DrivingScenario.HeavyTraffic => new(0.35, 0.40, 0.50, 0.10, 5, 45),
            DrivingScenario.DistractedDriver =>new(0.55, 0.10, 0.50, 0.40, 40, 120),
            DrivingScenario.Clean => new(0.00, 1.00, 0.00, 0.00, 35, 85),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown driving scenario.")
        };
    }
    private sealed record ScenarioProfile(
        double ViolationProbability,
        double LowSeverityProbability,
        double MediumSeverityProbability,
        double HighSeverityProbability,
        double MinSpeedKmh,
        double MaxSpeedKmh);
}
