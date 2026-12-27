using System.Threading.Channels;
using SafeDrive.Simulator.MissionControl;

namespace SafeDrive.API.MissionControl;

public sealed record DriverSimulationJob(
    int TripId,
    int DriverId,
    DrivingScenario Scenario
);

public sealed class DriverSimulationQueue
{
    private readonly Channel<DriverSimulationJob> _jobs =
        Channel.CreateUnbounded<DriverSimulationJob>(
            new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            });

    public bool Enqueue(DriverSimulationJob job)
    {
        return _jobs.Writer.TryWrite(job);
    }

    public IAsyncEnumerable<DriverSimulationJob> ReadAllAsync(
        CancellationToken cancellationToken)
    {
        return _jobs.Reader.ReadAllAsync(cancellationToken);
    }
}