
using System.Threading.Channels;
using Microsoft.Extensions.Options;
using SafeDrive.Simulator.MissionControl;
using SafeDrive.Simulator.Models;

namespace SafeDrive.API.MissionControl;

public enum MissionCancelResult
{
    NotFound,
    AlreadyFinished,
    Accepted
}

internal sealed record MissionWorkItem(
    Guid Id,
    DrivingScenario Scenario,
    int VehicleId,
    CancellationToken CancellationToken);

public sealed class MissionControlStore(
    IOptions<MissionControlOptions> options)
{
    private sealed class Run
    {
        public Guid Id { get; init; }
        public DrivingScenario Scenario { get; init; }
        public int VehicleId { get; init; }

        public string Status { get; set; } = "Queued";

        public DateTime QueuedAtUtc { get; init; }
        public DateTime? StartedAtUtc { get; set; }
        public DateTime? FinishedAtUtc { get; set; }

        public SimulationProgress? Progress { get; set; }
        public SimulationResult? Result { get; set; }
        public string? Error { get; set; }

        public CancellationTokenSource Cancellation { get; } = new();
    }

    private readonly object _sync = new();
    private readonly Dictionary<Guid, Run> _runs = new();

    private readonly Channel<Guid> _queue =
        Channel.CreateBounded<Guid>(
            new BoundedChannelOptions(1)
            {
                SingleReader = true,
                SingleWriter = false,
                FullMode = BoundedChannelFullMode.Wait
            });

    private Guid? _activeRunId;

    public bool TryStart(
        DrivingScenario scenario,
        int vehicleId,
        out SimulationStatusResponse? response)
    {
        lock (_sync)
        {
            response = null;

            if (_activeRunId.HasValue)
                return false;

            var run = new Run
            {
                Id = Guid.NewGuid(),
                Scenario = scenario,
                VehicleId = vehicleId,
                QueuedAtUtc = DateTime.UtcNow
            };

            _runs.Add(run.Id, run);
            _activeRunId = run.Id;

            if (!_queue.Writer.TryWrite(run.Id))
            {
                _runs.Remove(run.Id);
                _activeRunId = null;
                return false;
            }

            response = Snapshot(run);
            return true;
        }
    }

    public SimulationStatusResponse? GetStatus(Guid id)
    {
        lock (_sync)
        {
            return _runs.TryGetValue(id, out var run)
                ? Snapshot(run)
                : null;
        }
    }

    public MissionCancelResult Cancel(Guid id)
    {
        lock (_sync)
        {
            if (!_runs.TryGetValue(id, out var run))
                return MissionCancelResult.NotFound;

            if (run.Status is "Completed" or "Cancelled" or "Failed")
                return MissionCancelResult.AlreadyFinished;

            if (run.Status != "Cancelling")
            {
                run.Status = "Cancelling";
                run.Cancellation.Cancel();
            }

            return MissionCancelResult.Accepted;
        }
    }

    internal IAsyncEnumerable<Guid> ReadQueueAsync(
        CancellationToken cancellationToken)
    {
        return _queue.Reader.ReadAllAsync(cancellationToken);
    }

    internal MissionWorkItem GetWorkItem(Guid id)
    {
        lock (_sync)
        {
            var run = _runs[id];

            return new MissionWorkItem(
                run.Id,
                run.Scenario,
                run.VehicleId,
                run.Cancellation.Token);
        }
    }

    internal void MarkRunning(Guid id)
    {
        lock (_sync)
        {
            var run = _runs[id];

            if (run.Status == "Queued")
            {
                run.Status = "Running";
                run.StartedAtUtc = DateTime.UtcNow;
            }
        }
    }

    internal void ReportProgress(Guid id, SimulationProgress progress)
    {
        lock (_sync)
        {
            var run = _runs[id];

            if (run.Status is "Running" or "Cancelling")
                run.Progress = progress;
        }
    }

    internal void MarkCompleted(Guid id, SimulationResult result)
    {
        lock (_sync)
        {
            var run = _runs[id];

            run.Result = result;
            run.Status = result.WasCancelled
                ? "Cancelled"
                : "Completed";

            Finish(run);
        }
    }

    internal void MarkCancelled(Guid id)
    {
        lock (_sync)
        {
            var run = _runs[id];
            run.Status = "Cancelled";
            Finish(run);
        }
    }

    internal void MarkFailed(Guid id, string error)
    {
        lock (_sync)
        {
            var run = _runs[id];

            run.Status = "Failed";
            run.Error = error;

            Finish(run);
        }
    }

    private void Finish(Run run)
    {
        run.FinishedAtUtc = DateTime.UtcNow;

        if (_activeRunId == run.Id)
            _activeRunId = null;
    }

    private SimulationStatusResponse Snapshot(Run run)
    {
        var progressPercent = 0;

        if (run.Status == "Completed")
        {
            progressPercent = 100;
        }
        else if (run.StartedAtUtc.HasValue)
        {
            var until = run.FinishedAtUtc ?? DateTime.UtcNow;

            var elapsed = Math.Max(
                0,
                (until - run.StartedAtUtc.Value).TotalSeconds);

            var duration = Math.Max(
                1,
                options.Value.DurationSeconds);

            progressPercent = (int)Math.Clamp(
                elapsed / duration * 100,
                0,
                99);
        }

        return new SimulationStatusResponse(
            run.Id,
            run.Scenario.ToString(),
            run.VehicleId,
            run.Status,
            progressPercent,
            run.Progress,
            run.Result,
            run.Error,
            run.QueuedAtUtc,
            run.StartedAtUtc,
            run.FinishedAtUtc);
    }
}
