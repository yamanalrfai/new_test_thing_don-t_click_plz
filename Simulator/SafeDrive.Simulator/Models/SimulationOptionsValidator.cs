using SafeDrive.Core.Enums;

namespace SafeDrive.Simulator.Models;

internal static class SimulationOptionsValidator
{
    public static void Validate(SimulationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.StartedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("StartedAtUtc must be in UTC.", nameof(options));

        if (options.Duration <= TimeSpan.Zero)
            throw new ArgumentException("Duration must be positive.", nameof(options));

        if (options.EventCheckInterval <= TimeSpan.Zero)
            throw new ArgumentException("EventCheckInterval must be positive.", nameof(options));

        if (!double.IsFinite(options.StartLatitude) ||
            options.StartLatitude is < -90 or > 90 ||
            !double.IsFinite(options.StartLongitude) ||
            options.StartLongitude is < -180 or > 180)
            throw new ArgumentException("Invalid starting GPS coordinates.", nameof(options));

        if (!double.IsFinite(options.MinSpeedKmh) ||
            !double.IsFinite(options.MaxSpeedKmh) ||
            options.MinSpeedKmh < 0 ||
            options.MaxSpeedKmh < options.MinSpeedKmh)
            throw new ArgumentException("Invalid speed range.", nameof(options));

        var probabilities = new[]
        {
            options.ViolationProbability,
            options.LowSeverityProbability,
            options.MediumSeverityProbability,
            options.HighSeverityProbability
        };

        if (probabilities.Any(probability =>
            !double.IsFinite(probability) || probability < 0 || probability > 1))
            throw new ArgumentException("Probabilities must be between 0 and 1.", nameof(options));

        var severityTotal = options.LowSeverityProbability +
            options.MediumSeverityProbability +
            options.HighSeverityProbability;

        if (Math.Abs(severityTotal - 1.0) > 0.000001)
            throw new ArgumentException("Severity probabilities must sum to 1.", nameof(options));

        var weights = options.EventTypeWeights;
        if (weights is null ||
            weights.Count == 0 ||
            weights.Any(pair =>
                !Enum.IsDefined(pair.Key) ||
                !double.IsFinite(pair.Value) ||
                pair.Value < 0) ||
            !double.IsFinite(weights.Values.Sum()) ||
            weights.Values.Sum() <= 0)
            throw new ArgumentException(
                "Event type weights must be valid and have a positive total.",
                nameof(options));
    }
}
