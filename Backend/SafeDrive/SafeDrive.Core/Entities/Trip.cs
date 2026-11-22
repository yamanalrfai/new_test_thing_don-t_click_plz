using SafeDrive.Core.Enums;
using SafeDrive.Core.Entities;

namespace SafeDrive.Core.Entities;
public class Trip
{
    public int Id { get; set; }
    public int DriverId { get; set; }
    public int VehicleId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public decimal DistanceKm { get; set; }
    public decimal Score { get; set; }
    public TripStatus Status { get; set; } = TripStatus.InProgress;

    public Vehicle? Vehicle { get; set; }
    public User? Driver { get; set; }
    public List<DrivingEvent> DrivingEvents { get; set; } = new();
}