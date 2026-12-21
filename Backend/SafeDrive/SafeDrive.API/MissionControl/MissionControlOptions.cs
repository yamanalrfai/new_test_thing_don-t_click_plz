
namespace SafeDrive.API.MissionControl;

public sealed class MissionControlOptions
{
    public bool Enabled { get; set; } = false;

    public string ApiBaseUrl { get; set; } = string.Empty;
    public string DriverEmail { get; set; } = string.Empty;
    public string DriverPassword { get; set; } = string.Empty;

    public int DurationSeconds { get; set; } = 180;
    public int EventCheckIntervalSeconds { get; set; } = 3;

    public double StartLatitude { get; set; } = 31.95;
    public double StartLongitude { get; set; } = 35.91;

    public int RandomSeed { get; set; } = 42;
    public decimal DistanceKm { get; set; } = 12.5m;
}
