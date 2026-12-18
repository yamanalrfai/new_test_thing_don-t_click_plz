
using Microsoft.Extensions.Options;
using SafeDrive.Simulator.Api;
using SafeDrive.Simulator.MissionControl;
using SafeDrive.Simulator.Models;
using SafeDrive.Simulator.Runner;

namespace SafeDrive.API.MissionControl;

public sealed class MissionControlWorker(
    MissionControlStore store,
    IHttpClientFactory httpClientFactory,
    IOptions<MissionControlOptions> options,
    ILogger<MissionControlWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var id in store.ReadQueueAsync(stoppingToken))
            {
                var work = store.GetWorkItem(id);

                using var linkedCancellation =
                    CancellationTokenSource.CreateLinkedTokenSource(
                        work.CancellationToken,
                        stoppingToken);

                try
                {
                    linkedCancellation.Token.ThrowIfCancellationRequested();

                    store.MarkRunning(id);

                    var config = options.Value;

                    using var httpClient =
                        httpClientFactory.CreateClient("MissionSimulator");

                    httpClient.BaseAddress = new Uri(
                        config.ApiBaseUrl.TrimEnd('/') + "/",
                        UriKind.Absolute);

                    var apiClient = new SimulatorApiClient(httpClient);

                    var runner = new SimulationRunner(
                        apiClient,
                        TimeProvider.System,
                        TextWriter.Null);

                    var simulationOptions =
                        ScenarioConfiguration.CreateOptions(
                            work.Scenario,
                            config.StartLatitude,
                            config.StartLongitude,
                            config.RandomSeed,
                            startedAtUtc: DateTime.UtcNow,
                            duration: TimeSpan.FromSeconds(
                                config.DurationSeconds),
                            eventCheckInterval: TimeSpan.FromSeconds(
                                config.EventCheckIntervalSeconds));

                    var progress = new SynchronousProgress<SimulationProgress>(
                        value => store.ReportProgress(id, value));

                    var result = await runner.RunAsync(
                        work.Scenario,
                        simulationOptions,
                        config.DriverEmail,
                        config.DriverPassword,
                        work.VehicleId,
                        config.DistanceKm,
                        progress,
                        linkedCancellation.Token);

                    store.MarkCompleted(id, result);

                    logger.LogInformation(
                        "Simulation {SimulationId} finished. Trip: {TripId}, Cancelled: {Cancelled}",
                        id,
                        result.Trip.Id,
                        result.WasCancelled);
                }
                catch (OperationCanceledException)
                    when (linkedCancellation.IsCancellationRequested)
                {
                    store.MarkCancelled(id);

                    logger.LogInformation(
                        "Simulation {SimulationId} cancelled.",
                        id);
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Simulation {SimulationId} failed.",
                        id);

                    var publicError = exception is HttpRequestException httpError
                        && httpError.StatusCode.HasValue
                        ? $"Simulator API returned HTTP {(int)httpError.StatusCode.Value}. Check the demo driver, vehicle and active trip."
                        : "Simulation failed. Check the backend server logs.";

                    store.MarkFailed(id, publicError);
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // The application is shutting down.
        }
    }

    private sealed class SynchronousProgress<T>(
        Action<T> callback) : IProgress<T>
    {
        public void Report(T value) => callback(value);
    }
}
