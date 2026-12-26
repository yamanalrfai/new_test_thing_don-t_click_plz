
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using SafeDrive.API.Hubs;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Simulator.MissionControl;
using SafeDrive.Simulator.Models;

namespace SafeDrive.API.MissionControl;

public sealed class DriverSimulationWorker(
    DriverSimulationQueue queue,
    IServiceScopeFactory scopeFactory,
    IHubContext<SafetyHub> hub,
    IOptions<MissionControlOptions> options,
    ILogger<DriverSimulationWorker> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        try
        {
            await foreach (
                var job in queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await RunSimulationAsync(job, stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Driver simulation failed for Trip {TripId}",
                        job.TripId);
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Application shutdown.
        }
    }

    private async Task RunSimulationAsync(
        DriverSimulationJob job,
        CancellationToken cancellationToken)
    {
        var config = options.Value;

        var durationSeconds = Math.Max(
            1, config.DurationSeconds);

        var intervalSeconds = Math.Max(
            1, config.EventCheckIntervalSeconds);

        var startedAt = DateTime.UtcNow;
        var duration = TimeSpan.FromSeconds(durationSeconds);

        var simulationOptions =
            ScenarioConfiguration.CreateOptions(
                job.Scenario,
                config.StartLatitude,
                config.StartLongitude,
                config.RandomSeed,
                startedAtUtc: startedAt,
                duration: duration,
                eventCheckInterval:
                    TimeSpan.FromSeconds(intervalSeconds));

        var events = ScenarioConfiguration
            .CreateBehavior(job.Scenario)
            .GenerateEvents(simulationOptions)
            .OrderBy(e => e.OccurredAt)
            .ToArray();

        var nextEventIndex = 0;
        var elapsedSeconds = 0;

        logger.LogInformation(
            "Started scenario {Scenario} for Trip {TripId}",
            job.Scenario,
            job.TripId);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var targetTime =
                startedAt.AddSeconds(elapsedSeconds);

            var delay = targetTime - DateTime.UtcNow;

            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, cancellationToken);
            }

            await using var scope =
                scopeFactory.CreateAsyncScope();

            var tripRepo = scope.ServiceProvider
                .GetRequiredService<ITripRepository>();

            var trip = await tripRepo
                .GetByIdWithDriverAsync(job.TripId);

            // Stop generating events if the trip was ended.
            // This does NOT end the trip automatically.
            if (trip is null ||
                trip.DriverId != job.DriverId ||
                trip.Status != TripStatus.InProgress)
            {
                logger.LogInformation(
                    "Simulation stopped: Trip {TripId} is no longer active.",
                    job.TripId);
                return;
            }

            var location = GetLocation(
                targetTime,
                startedAt,
                duration,
                events,
                config.StartLatitude,
                config.StartLongitude);

            await hub.Clients
                .Group(SafetyHub.SafetyGroup)
                .SendAsync(
                    "TripLocationReceived",
                    new
                    {
                        TripId = job.TripId,
                        DriverId = job.DriverId,
                        Latitude = location.Latitude,
                        Longitude = location.Longitude,
                        OccurredAt = DateTime.UtcNow
                    },
                    cancellationToken);

            var eventService = scope.ServiceProvider
                .GetRequiredService<IDrivingEventService>();

            while (
                nextEventIndex < events.Length &&
                events[nextEventIndex].OccurredAt <= targetTime)
            {
                var drivingEvent = events[nextEventIndex];

                await eventService.CreateAsync(
                    job.TripId,
                    job.DriverId,
                    new CreateDrivingEventDto(
                        drivingEvent.Type,
                        drivingEvent.Severity,
                        drivingEvent.SpeedKmh,
                        drivingEvent.Latitude,
                        drivingEvent.Longitude,
                        DateTime.UtcNow
                    ));

                nextEventIndex++;
            }

            if (elapsedSeconds >= durationSeconds)
                break;

            elapsedSeconds = Math.Min(
                durationSeconds,
                elapsedSeconds + intervalSeconds);
        }

        logger.LogInformation(
            "Scenario events completed for Trip {TripId}. Trip remains open.",
            job.TripId);
    }

    private static (double Latitude, double Longitude)
        GetLocation(
            DateTime time,
            DateTime start,
            TimeSpan duration,
            SimulatedDrivingEvent[] events,
            double startLatitude,
            double startLongitude)
    {
        var previousTime = start;
        var previousLatitude = startLatitude;
        var previousLongitude = startLongitude;

        foreach (var drivingEvent in events)
        {
            if (time <= drivingEvent.OccurredAt &&
                drivingEvent.OccurredAt > previousTime)
            {
                var progress = Math.Clamp(
                    (time - previousTime).TotalSeconds /
                    (drivingEvent.OccurredAt - previousTime)
                        .TotalSeconds,
                    0,
                    1);

                return (
                    previousLatitude +
                    (drivingEvent.Latitude - previousLatitude)
                    * progress,

                    previousLongitude +
                    (drivingEvent.Longitude - previousLongitude)
                    * progress
                );
            }

            previousTime = drivingEvent.OccurredAt;
            previousLatitude = drivingEvent.Latitude;
            previousLongitude = drivingEvent.Longitude;
        }

        var endTime = start + duration;

        var remainingSeconds = Math.Max(
            1, (endTime - previousTime).TotalSeconds);

        var remainingProgress = Math.Clamp(
            (time - previousTime).TotalSeconds /
            remainingSeconds,
            0,
            1);

        // Synthetic route extension for the Demo.
        return (
            previousLatitude + 0.002 * remainingProgress,
            previousLongitude + 0.003 * remainingProgress
        );
    }
}
