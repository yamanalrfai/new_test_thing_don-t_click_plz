namespace SafeDrive.Core.Entities;

using SafeDrive.Core.Enums;
using UserEntity = SafeDrive.Core.Entities.User.User;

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
    public UserEntity? Driver { get; set; }
    public List<DrivingEvent> DrivingEvents { get; set; } = new();
}
