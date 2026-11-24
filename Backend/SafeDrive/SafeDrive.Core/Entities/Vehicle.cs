using SafeDrive.Core.Enums;

namespace SafeDrive.Core.Entities;
public class Vehicle
{
    public int Id { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public VehicleType Type { get; set; }
    public int Year { get; set; }
    public string? PhotoUrl { get; set; }
    public bool IsActive { get; set; } = true;

    public List<Trip> Trips { get; set; } = new();
}