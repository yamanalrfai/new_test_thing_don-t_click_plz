using System.Net.Http;
using SafeDrive.Simulator.Api;
using SafeDrive.Simulator.Behaviors;
using SafeDrive.Simulator.MissionControl;
using SafeDrive.Simulator.Models;
using SafeDrive.Core.DTOs.Trips;

namespace SafeDrive.Simulator.Runner;

public sealed class SimulationRunner
{
    private readonly ISimulatorApiClient _apiClient;
    private readonly TimeProvider _timeProvider;
    private readonly TextWriter _output;

    public SimulationRunner(
        ISimulatorApiClient apiClient,
        TimeProvider? timeProvider = null,
        TextWriter? output = null)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _timeProvider = timeProvider ?? TimeProvider.System;
        _output = output ?? Console.Out;
    }

    public Task<SimulationResult> RunAsync(
        DrivingScenario scenario,
        SimulationOptions options,
        string email,
        string password,
        int vehicleId,
        decimal distanceKm,
        IProgress<SimulationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var scenarioOptions = ScenarioConfiguration.ApplyProfile(scenario, options);
        return RunAsync(
            ScenarioConfiguration.CreateBehavior(scenario),
            scenarioOptions,
            scenario,
            email,
            password,
            vehicleId,
            distanceKm,
            progress,
            cancellationToken);
    }

    public Task<SimulationResult> RunAsync(
        IDrivingBehavior behavior,
        SimulationOptions options,
        string email,
        string password,
        int vehicleId,
        decimal distanceKm,
        IProgress<SimulationProgress>? progress = null,
        CancellationToken cancellationToken = default) =>
        RunAsync(
            behavior,
            options,
            scenario: null,
            email,
            password,
            vehicleId,
            distanceKm,
            progress,
            cancellationToken);

    private async Task<SimulationResult> RunAsync(
        IDrivingBehavior behavior,
        SimulationOptions options,
        DrivingScenario? scenario,
        string email,
        string password,
        int vehicleId,
        decimal distanceKm,
        IProgress<SimulationProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(behavior);
        SimulationOptionsValidator.Validate(options);

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Password is required.", nameof(password));
        if (vehicleId <= 0)
            throw new ArgumentOutOfRangeException(nameof(vehicleId));
        if (distanceKm <= 0)
            throw new ArgumentOutOfRangeException(nameof(distanceKm));

        await _apiClient.LoginAsync(email, password, cancellationToken);
        var activeTrip = await _apiClient.StartTripAsync(vehicleId, cancellationToken);
        if (activeTrip.Id <= 0)
            throw new InvalidOperationException("The API returned an invalid trip ID.");

        var simulationOptions = options with
        {
            StartedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };
        IReadOnlyList<SimulatedDrivingEvent> generatedEvents = Array.Empty<SimulatedDrivingEvent>();
        var failures = new List<SimulationRequestFailure>();
        var successfulRequests = 0;
        var completedEvents = 0;
        var wasCancelled = false;
        TripResponseDto completedTrip;

        try
        {
            generatedEvents = behavior.GenerateEvents(simulationOptions);
            ValidateGeneratedEvents(generatedEvents, simulationOptions);

            foreach (var drivingEvent in generatedEvents)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var delay = drivingEvent.OccurredAt - _timeProvider.GetUtcNow().UtcDateTime;
                if (delay > TimeSpan.Zero)
                    await Task.Delay(delay, _timeProvider, cancellationToken);

                try
                {
                    await _apiClient.SendDrivingEventAsync(
                        activeTrip.Id,
                        drivingEvent,
                        cancellationToken);
                    successfulRequests++;
                }
                catch (HttpRequestException exception)
                {
                    failures.Add(new(
                        drivingEvent.OccurredAt,
                        exception.StatusCode?.ToString() ?? nameof(HttpRequestException)));
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    failures.Add(new(drivingEvent.OccurredAt, "Request timed out."));
                }

                completedEvents++;
                progress?.Report(new SimulationProgress(
                    generatedEvents.Count,
                    completedEvents,
                    successfulRequests,
                    failures.Count,
                    drivingEvent.OccurredAt));
            }

            var endTime = simulationOptions.StartedAtUtc + simulationOptions.Duration;
            var remaining = endTime - _timeProvider.GetUtcNow().UtcDateTime;
            if (remaining > TimeSpan.Zero)
                await Task.Delay(remaining, _timeProvider, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            wasCancelled = true;
        }
        finally
        {
            completedTrip = await _apiClient.EndTripAsync(
                activeTrip.Id,
                distanceKm,
                CancellationToken.None);
        }

        progress?.Report(new SimulationProgress(
            generatedEvents.Count,
            completedEvents,
            successfulRequests,
            failures.Count,
            completedEvents == 0 ? null : generatedEvents[completedEvents - 1].OccurredAt));

        var result = new SimulationResult(
            scenario,
            completedTrip,
            generatedEvents.Count,
            successfulRequests,
            failures.AsReadOnly(),
            wasCancelled);
        var scenarioName = scenario?.ToString() ?? "Custom";
        var finalStatus = wasCancelled ? "cancelled" : "completed";
        _output.WriteLine(
            $"{scenarioName} simulation {finalStatus}. Trip {result.Trip.Id}, score {result.Trip.Score}; " +
            $"events generated: {result.GeneratedEvents}, uploaded: {result.SuccessfulEventRequests}, " +
            $"failed uploads: {result.FailedEventRequests.Count}.");

        return result;
    }

    private static void ValidateGeneratedEvents(
        IReadOnlyList<SimulatedDrivingEvent> generatedEvents,
        SimulationOptions options)
    {
        ArgumentNullException.ThrowIfNull(generatedEvents);

        var tripEnd = options.StartedAtUtc + options.Duration;
        var previousTimestamp = options.StartedAtUtc;
        foreach (var drivingEvent in generatedEvents)
        {
            if (drivingEvent.OccurredAt.Kind != DateTimeKind.Utc ||
                drivingEvent.OccurredAt < previousTimestamp ||
                drivingEvent.OccurredAt > tripEnd)
                throw new InvalidOperationException(
                    "Generated event timestamps must be chronological, UTC, and within the trip.");

            if (!Enum.IsDefined(drivingEvent.Type) ||
                !Enum.IsDefined(drivingEvent.Severity) ||
                !double.IsFinite(drivingEvent.SpeedKmh) ||
                drivingEvent.SpeedKmh < 0 ||
                !double.IsFinite(drivingEvent.Latitude) ||
                drivingEvent.Latitude is < -90 or > 90 ||
                !double.IsFinite(drivingEvent.Longitude) ||
                drivingEvent.Longitude is < -180 or > 180)
                throw new InvalidOperationException("Generated event contains invalid data.");

            previousTimestamp = drivingEvent.OccurredAt;
        }
    }
}
