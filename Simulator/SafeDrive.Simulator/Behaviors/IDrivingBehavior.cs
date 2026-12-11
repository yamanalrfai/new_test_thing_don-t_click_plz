using SafeDrive.Simulator.Models;

namespace SafeDrive.Simulator.Behaviors;

public interface IDrivingBehavior
{
    IReadOnlyList<SimulatedDrivingEvent> GenerateEvents(
        SimulationOptions options);
}