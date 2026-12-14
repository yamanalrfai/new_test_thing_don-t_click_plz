using System.Net;
using Moq;
using LoginResponseDto = SafeDrive.Core.DTOs.Auth.LoginDto.LoginResponseDto;
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Enums;
using SafeDrive.Simulator.Api;
using SafeDrive.Simulator.Behaviors;
using SafeDrive.Simulator.MissionControl;
using SafeDrive.Simulator.Models;
using SafeDrive.Simulator.Runner;
using Xunit;

namespace SafeDrive.Tests.Simulator;

public class SimulatorRoleTests
{
    [Fact]
    public void RiskyDrivingBehavior_GeneratesDeterministicValidEvents()
    {
        var options = CreateOptions() with
        {
            Duration = TimeSpan.FromSeconds(20),
            EventCheckInterval = TimeSpan.FromSeconds(1),
            ViolationProbability = 1,
            LowSeverityProbability = 0.05,
            MediumSeverityProbability = 0.55,
            HighSeverityProbability = 0.4
        };
        var behavior = new RiskyDrivingBehavior();

        var firstRun = behavior.GenerateEvents(options);
        var secondRun = behavior.GenerateEvents(options);

        Assert.Equal(firstRun, secondRun);
        Assert.Equal(20, firstRun.Count);
        Assert.All(firstRun, drivingEvent =>
        {
            Assert.Contains(drivingEvent.Type, Enum.GetValues<EventType>());
            Assert.Contains(drivingEvent.Severity, Enum.GetValues<SeverityLevel>());
            Assert.InRange(drivingEvent.SpeedKmh, options.MinSpeedKmh, options.MaxSpeedKmh);
            Assert.InRange(drivingEvent.Latitude, -90, 90);
            Assert.InRange(drivingEvent.Longitude, -180, 180);
            Assert.Equal(DateTimeKind.Utc, drivingEvent.OccurredAt.Kind);
        });
        Assert.Equal(firstRun.OrderBy(drivingEvent => drivingEvent.OccurredAt), firstRun);
    }

    [Fact]
    public void ScenarioConfiguration_CleanScenarioHasNoViolations()
    {
        var options = ScenarioConfiguration.CreateOptions(
            DrivingScenario.Clean,
            startLatitude: 31.95,
            startLongitude: 35.91,
            randomSeed: 42,
            duration: TimeSpan.FromSeconds(60));

        var events = ScenarioConfiguration.CreateBehavior(DrivingScenario.Clean)
            .GenerateEvents(options);

        Assert.Empty(events);
        Assert.Equal(0, options.ViolationProbability);
        Assert.Equal(1, options.LowSeverityProbability);
    }

    [Fact]
    public void ScenarioConfiguration_RiskyScenarioGeneratesMoreViolationsThanSafeScenario()
    {
        var safeOptions = ScenarioConfiguration.CreateOptions(
            DrivingScenario.Safe,
            31.95,
            35.91,
            randomSeed: 17,
            duration: TimeSpan.FromSeconds(120),
            eventCheckInterval: TimeSpan.FromSeconds(1));
        var riskyOptions = ScenarioConfiguration.CreateOptions(
            DrivingScenario.Risky,
            31.95,
            35.91,
            randomSeed: 17,
            duration: TimeSpan.FromSeconds(120),
            eventCheckInterval: TimeSpan.FromSeconds(1));

        var safeEvents = ScenarioConfiguration.CreateBehavior(DrivingScenario.Safe)
            .GenerateEvents(safeOptions);
        var riskyEvents = ScenarioConfiguration.CreateBehavior(DrivingScenario.Risky)
            .GenerateEvents(riskyOptions);

        Assert.True(safeEvents.Count < riskyEvents.Count);
        Assert.Equal(0.10, safeOptions.ViolationProbability);
        Assert.Equal(0.50, riskyOptions.ViolationProbability);
    }

    [Fact]
    public async Task RunAsync_TracksFailedEventRequestsAndEndsTrip()
    {
        var apiClient = CreateApiClient();
        apiClient.Setup(client => client.SendDrivingEventAsync(
                12,
                It.IsAny<SimulatedDrivingEvent>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Unavailable", null, HttpStatusCode.ServiceUnavailable));
        var options = CreateOptions() with { Duration = TimeSpan.FromMilliseconds(1) };
        var behavior = new OneEventBehavior();
        var runner = new SimulationRunner(apiClient.Object, output: TextWriter.Null);

        var result = await runner.RunAsync(
            behavior,
            options,
            "driver@example.com",
            "password",
            vehicleId: 7,
            distanceKm: 1m);

        Assert.Equal(1, result.GeneratedEvents);
        Assert.Equal(0, result.SuccessfulEventRequests);
        Assert.Single(result.FailedEventRequests);
        Assert.Equal(HttpStatusCode.ServiceUnavailable.ToString(), result.FailedEventRequests[0].Error);
        apiClient.Verify(client => client.EndTripAsync(12, 1m, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RunAsync_TracksSuccessfulEventRequests()
    {
        var apiClient = CreateApiClient();
        apiClient.Setup(client => client.SendDrivingEventAsync(
                12,
                It.IsAny<SimulatedDrivingEvent>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var runner = new SimulationRunner(apiClient.Object, output: TextWriter.Null);

        var result = await runner.RunAsync(
            new OneEventBehavior(),
            CreateOptions() with { Duration = TimeSpan.FromMilliseconds(1) },
            "driver@example.com",
            "password",
            vehicleId: 7,
            distanceKm: 1m);

        Assert.Equal(1, result.SuccessfulEventRequests);
        Assert.Empty(result.FailedEventRequests);
        apiClient.Verify(client => client.SendDrivingEventAsync(
            12,
            It.IsAny<SimulatedDrivingEvent>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RunAsync_WhenCancelled_EndsTripAndReturnsCancelledResult()
    {
        var apiClient = CreateApiClient();
        apiClient.Setup(client => client.SendDrivingEventAsync(
                12,
                It.IsAny<SimulatedDrivingEvent>(),
                It.IsAny<CancellationToken>()))
            .Returns<int, SimulatedDrivingEvent, CancellationToken>(
                (_, _, cancellationToken) => Task.Delay(Timeout.Infinite, cancellationToken));
        var options = CreateOptions() with { Duration = TimeSpan.FromSeconds(2) };
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(25));
        var runner = new SimulationRunner(apiClient.Object, output: TextWriter.Null);

        var result = await runner.RunAsync(
            new OneEventBehavior(),
            options,
            "driver@example.com",
            "password",
            vehicleId: 7,
            distanceKm: 1m,
            cancellationToken: cancellation.Token);

        Assert.True(result.WasCancelled);
        apiClient.Verify(client => client.EndTripAsync(12, 1m, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Mock<ISimulatorApiClient> CreateApiClient()
    {
        var client = new Mock<ISimulatorApiClient>();
        client.Setup(api => api.LoginAsync("driver@example.com", "password", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LoginResponseDto("token", DateTime.UtcNow.AddMinutes(5)));
        client.Setup(api => api.StartTripAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateTrip(12));
        client.Setup(api => api.EndTripAsync(12, 1m, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateTrip(12));
        return client;
    }

    private static TripResponseDto CreateTrip(int id) => new(
        id,
        1,
        "Driver",
        7,
        "TEST-1",
        "Vehicle",
        DateTime.UtcNow,
        null,
        0m,
        100m,
        TripStatus.InProgress);

    private static SimulationOptions CreateOptions() => new(
        DateTime.UtcNow,
        TimeSpan.FromSeconds(1),
        TimeSpan.FromMilliseconds(1),
        31.95,
        35.91,
        42,
        1,
        0.05,
        0.55,
        0.4,
        40,
        150,
        Enum.GetValues<EventType>().ToDictionary(eventType => eventType, _ => 1.0));

    private sealed class OneEventBehavior : IDrivingBehavior
    {
        public IReadOnlyList<SimulatedDrivingEvent> GenerateEvents(SimulationOptions options) =>
        [
            new SimulatedDrivingEvent(
                EventType.Speeding,
                SeverityLevel.High,
                100,
                options.StartLatitude,
                options.StartLongitude,
                options.StartedAtUtc)
        ];
    }
}
