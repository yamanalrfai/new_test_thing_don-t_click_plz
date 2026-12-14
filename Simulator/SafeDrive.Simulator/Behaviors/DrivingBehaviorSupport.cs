using SafeDrive.Core.Enums;
using SafeDrive.Simulator.Models;

namespace SafeDrive.Simulator.Behaviors;

internal static class DrivingBehaviorSupport
{
    public static SeverityLevel SelectSeverity(
        Random random,
        SimulationOptions options)
    {
        var value = random.NextDouble();

        if (value < options.LowSeverityProbability)
            return SeverityLevel.Low;

        if (value < options.LowSeverityProbability + options.MediumSeverityProbability)
            return SeverityLevel.Medium;

        return SeverityLevel.High;
    }

    public static EventType SelectEventType(
        Random random,
        IReadOnlyDictionary<EventType, double> weights)
    {
        var orderedWeights = weights.OrderBy(pair => pair.Key).ToArray();
        var selection = random.NextDouble() * orderedWeights.Sum(pair => pair.Value);

        foreach (var pair in orderedWeights)
        {
            selection -= pair.Value;
            if (selection < 0)
                return pair.Key;
        }

        return orderedWeights.Last(pair => pair.Value > 0).Key;
    }

    public static double NextDouble(Random random, double min, double max) =>
        min + random.NextDouble() * (max - min);

    public static void MovePosition(
        ref double latitude,
        ref double longitude,
        double distanceKm,
        double headingDegrees)
    {
        const double earthRadiusKm = 6371.0;

        var heading = headingDegrees * Math.PI / 180.0;
        var latitudeRadians = latitude * Math.PI / 180.0;
        var latitudeChange = distanceKm * Math.Cos(heading) /
            earthRadiusKm * 180.0 / Math.PI;
        var longitudeChange = distanceKm * Math.Sin(heading) /
            (earthRadiusKm * Math.Max(0.000001, Math.Abs(Math.Cos(latitudeRadians)))) *
            180.0 / Math.PI;

        latitude = Math.Clamp(latitude + latitudeChange, -90, 90);
        longitude = Math.Clamp(longitude + longitudeChange, -180, 180);
    }
}
