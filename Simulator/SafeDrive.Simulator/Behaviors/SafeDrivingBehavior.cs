
using SafeDrive.Core.Enums;
using SafeDrive.Simulator.Models;

namespace SafeDrive.Simulator.Behaviors;

public sealed class SafeDrivingBehavior : IDrivingBehavior
{
    public IReadOnlyList<SimulatedDrivingEvent> GenerateEvents(
        SimulationOptions options)
    {
        ValidateOptions(options);

        var random = new Random(options.RandomSeed);
        var events = new List<SimulatedDrivingEvent>();

        double latitude = options.StartLatitude;
        double longitude = options.StartLongitude;

        double speed = options.MinSpeedKmh;
        double heading = random.NextDouble() * 360;

        var elapsed = options.EventCheckInterval;

        while (elapsed <= options.Duration)
        {
            // Smooth speed changes
            double targetSpeed = NextDouble(
                random,
                options.MinSpeedKmh,
                options.MaxSpeedKmh);

            double speedChange = Math.Clamp(
                targetSpeed - speed, -8.0, 8.0);

            speed = Math.Clamp(
                speed + speedChange,
                options.MinSpeedKmh,
                options.MaxSpeedKmh);

            // Small gradual changes in direction
            heading = (heading +
                NextDouble(random, -8, 8) + 360) % 360;

            // Move GPS position based on speed and elapsed time
            double distanceKm =
                speed * options.EventCheckInterval.TotalHours;

            MovePosition(
                ref latitude,
                ref longitude,
                distanceKm,
                heading);

            // Decide whether a violation occurs
            if (random.NextDouble() <
                options.ViolationProbability)
            {
                var eventType = SelectEventType(
                    random,
                    options.EventTypeWeights);

                var severity = SelectSeverity(
                    random,
                    options);

                var occurredAt =
                    options.StartedAtUtc.Add(elapsed);

                events.Add(new SimulatedDrivingEvent(
                    eventType,
                    severity,
                    speed,
                    latitude,
                    longitude,
                    occurredAt));
            }

            elapsed += options.EventCheckInterval;
        }

        return events.AsReadOnly();
    }

    private static SeverityLevel SelectSeverity(
        Random random,
        SimulationOptions options)
    {
        double value = random.NextDouble();

        if (value < options.LowSeverityProbability)
            return SeverityLevel.Low;

        if (value <
            options.LowSeverityProbability +
            options.MediumSeverityProbability)
            return SeverityLevel.Medium;

        return SeverityLevel.High;
    }

    private static EventType SelectEventType(
        Random random,
        IReadOnlyDictionary<EventType, double> weights)
    {
        double totalWeight = weights.Values.Sum();
        double selection = random.NextDouble() * totalWeight;

        foreach (var pair in weights.OrderBy(x => x.Key))
        {
            selection -= pair.Value;

            if (selection < 0)
                return pair.Key;
        }

        return weights.OrderBy(x => x.Key).Last().Key;
    }

    private static double NextDouble(
        Random random,
        double min,
        double max)
    {
        return min + random.NextDouble() * (max - min);
    }

    private static void MovePosition(
        ref double latitude,
        ref double longitude,
        double distanceKm,
        double headingDegrees)
    {
        const double earthRadiusKm = 6371.0;

        double heading =
            headingDegrees * Math.PI / 180.0;

        double latitudeRadians =
            latitude * Math.PI / 180.0;

        double latitudeChange =
            distanceKm * Math.Cos(heading) /
            earthRadiusKm * 180.0 / Math.PI;

        double longitudeChange =
            distanceKm * Math.Sin(heading) /
            (earthRadiusKm *
             Math.Max(0.000001, Math.Abs(Math.Cos(latitudeRadians))))
            * 180.0 / Math.PI;

        latitude = Math.Clamp(
            latitude + latitudeChange, -90, 90);

        longitude = Math.Clamp(
            longitude + longitudeChange, -180, 180);
    }

    private static void ValidateOptions(
        SimulationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.StartedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException(
                "StartedAtUtc must be in UTC.");

        if (options.Duration <= TimeSpan.Zero)
            throw new ArgumentException(
                "Duration must be positive.");

        if (options.EventCheckInterval <= TimeSpan.Zero)
            throw new ArgumentException(
                "EventCheckInterval must be positive.");

        if (!double.IsFinite(options.StartLatitude) ||
            options.StartLatitude is < -90 or > 90 ||
            !double.IsFinite(options.StartLongitude) ||
            options.StartLongitude is < -180 or > 180)
            throw new ArgumentException(
                "Invalid starting GPS coordinates.");

        if (!double.IsFinite(options.MinSpeedKmh) ||
            !double.IsFinite(options.MaxSpeedKmh) ||
            options.MinSpeedKmh < 0 ||
            options.MaxSpeedKmh < options.MinSpeedKmh)
            throw new ArgumentException(
                "Invalid speed range.");

        var probabilities = new[]
        {
            options.ViolationProbability,
            options.LowSeverityProbability,
            options.MediumSeverityProbability,
            options.HighSeverityProbability
        };

        if (probabilities.Any(p =>
            !double.IsFinite(p) || p < 0 || p > 1))
            throw new ArgumentException(
                "Probabilities must be between 0 and 1.");

        double severityTotal =
            options.LowSeverityProbability +
            options.MediumSeverityProbability +
            options.HighSeverityProbability;

        if (Math.Abs(severityTotal - 1.0) > 0.000001)
            throw new ArgumentException(
                "Severity probabilities must sum to 1.");

        if (options.EventTypeWeights is null ||
            options.EventTypeWeights.Count == 0 ||
            options.EventTypeWeights.Any(x =>
                !Enum.IsDefined(x.Key) ||
                !double.IsFinite(x.Value) ||
                x.Value < 0) ||
            options.EventTypeWeights.Values.Sum() <= 0)
            throw new ArgumentException(
                "Event type weights must be valid and have a positive total.");
    }
}
