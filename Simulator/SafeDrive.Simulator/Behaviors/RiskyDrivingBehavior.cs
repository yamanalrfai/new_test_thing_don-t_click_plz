using SafeDrive.Core.Enums;
using SafeDrive.Simulator.Models;

namespace SafeDrive.Simulator.Behaviors;

public sealed class RiskyDrivingBehavior : IDrivingBehavior
{
    public IReadOnlyList<SimulatedDrivingEvent> GenerateEvents(
        SimulationOptions options)
    {
        SimulationOptionsValidator.Validate(options);

        var random = new Random(options.RandomSeed);
        var events = new List<SimulatedDrivingEvent>();
        var latitude = options.StartLatitude;
        var longitude = options.StartLongitude;
        var speed = options.MinSpeedKmh;
        var heading = random.NextDouble() * 360;
        var elapsed = options.EventCheckInterval;

        while (elapsed <= options.Duration)
        {
            var targetSpeed = DrivingBehaviorSupport.NextDouble(
                random,
                options.MinSpeedKmh,
                options.MaxSpeedKmh);
            var speedChange = Math.Clamp(targetSpeed - speed, -20.0, 20.0);
            speed = Math.Clamp(
                speed + speedChange,
                options.MinSpeedKmh,
                options.MaxSpeedKmh);

            heading = (heading +
                DrivingBehaviorSupport.NextDouble(random, -25, 25) + 360) % 360;

            var distanceKm = speed * options.EventCheckInterval.TotalHours;
            DrivingBehaviorSupport.MovePosition(
                ref latitude,
                ref longitude,
                distanceKm,
                heading);

            if (random.NextDouble() < options.ViolationProbability)
            {
                events.Add(new SimulatedDrivingEvent(
                    DrivingBehaviorSupport.SelectEventType(
                        random,
                        options.EventTypeWeights),
                    DrivingBehaviorSupport.SelectSeverity(random, options),
                    speed,
                    latitude,
                    longitude,
                    options.StartedAtUtc.Add(elapsed)));
            }

            elapsed += options.EventCheckInterval;
        }

        return events.AsReadOnly();
    }
}
