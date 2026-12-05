using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Vehicles;
using SafeDrive.Core.Entities;

namespace SafeDrive.Core.Repository;

public interface IVehicleRepository
{
    Task<PagedResultDto<VehicleResponseDto>> GetPagedAsync(VehicleFilterDto filter);
    Task<Vehicle?> GetByIdAsync(int id);
    Task<bool> ExistsByPlateAsync(string plateNumber, int? excludeId = null);
    Task<Vehicle> AddAsync(Vehicle vehicle);
    Task UpdateAsync(Vehicle vehicle);
    Task DeleteAsync(Vehicle vehicle);
    Task<bool> HasTripsAsync(int vehicleId);
    Task<bool> HasInProgressTripsAsync(int vehicleId);
}