
using Microsoft.Extensions.Options;
using SafeDrive.API.MissionControl;
using SafeDrive.Simulator.MissionControl;
using Xunit;

namespace SafeDrive.Tests.MissionControl;

public class MissionControlStoreTests
{
    private static MissionControlStore CreateStore() =>
        new(Options.Create(new MissionControlOptions()));

    [Fact]
    public void TryStart_CreatesQueuedSimulation()
    {
        var store = CreateStore();

        var created = store.TryStart(
            DrivingScenario.Risky,
            5,
            out var simulation);

        Assert.True(created);
        Assert.NotNull(simulation);
        Assert.Equal("Risky", simulation.Scenario);
        Assert.Equal("Queued", simulation.Status);
        Assert.Equal(0, simulation.ProgressPercent);

        var stored = store.GetStatus(simulation.Id);

        Assert.NotNull(stored);
        Assert.Equal(simulation.Id, stored.Id);
    }

    [Fact]
    public void TryStart_RejectsSecondActiveSimulation()
    {
        var store = CreateStore();

        var first = store.TryStart(
            DrivingScenario.Safe, 5, out _);

        var second = store.TryStart(
            DrivingScenario.Risky, 6, out _);

        Assert.True(first);
        Assert.False(second);
    }

    [Fact]
    public void Cancel_RequestsCancellation()
    {
        var store = CreateStore();

        store.TryStart(
            DrivingScenario.HeavyTraffic,
            5,
            out var simulation);

        Assert.NotNull(simulation);

        var result = store.Cancel(simulation.Id);

        Assert.Equal(MissionCancelResult.Accepted, result);
        Assert.Equal(
            "Cancelling",
            store.GetStatus(simulation.Id)?.Status);
    }

    [Fact]
    public void Scenarios_ContainsAllFiveProfiles()
    {
        var scenarios = Enum.GetNames<DrivingScenario>();

        Assert.Contains("Safe", scenarios);
        Assert.Contains("Risky", scenarios);
        Assert.Contains("Clean", scenarios);
        Assert.Contains("HeavyTraffic", scenarios);
        Assert.Contains("DistractedDriver", scenarios);
    }
}
