using SafeDrive.Core.DTOs.Vehicles;
using SafeDrive.Core.Entities;

namespace SafeDrive.Core.Mappings;

public static class VehicleMappings
{
    public static VehicleResponseDto ToDto(this Vehicle vehicle) => new(
        vehicle.Id,
        vehicle.PlateNumber,
        vehicle.Model,
        vehicle.Type,
        vehicle.Year,
        vehicle.PhotoUrl,
        vehicle.IsActive
    );

    public static Vehicle ToEntity(this CreateVehicleDto dto) => new()
    {
        PlateNumber = dto.PlateNumber.Trim().ToUpper(),
        Model = dto.Model.Trim(),
        Type = dto.Type,
        Year = dto.Year,
        PhotoUrl = dto.PhotoUrl,
        IsActive = true
    };

    public static void ApplyUpdate(this Vehicle vehicle, UpdateVehicleDto dto)
    {
        vehicle.PlateNumber = dto.PlateNumber.Trim().ToUpper();
        vehicle.Model = dto.Model.Trim();
        vehicle.Type = dto.Type;
        vehicle.Year = dto.Year;
        vehicle.PhotoUrl = dto.PhotoUrl;
        vehicle.IsActive = dto.IsActive;
    }
}