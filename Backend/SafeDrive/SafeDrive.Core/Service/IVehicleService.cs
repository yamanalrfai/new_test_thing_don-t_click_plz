using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Vehicles;

namespace SafeDrive.Core.Service;

public interface IVehicleService
{
    Task<PagedResultDto<VehicleResponseDto>> GetVehiclesAsync(VehicleFilterDto filter);
    Task<VehicleResponseDto> GetVehicleByIdAsync(int id);
    Task<VehicleResponseDto> CreateVehicleAsync(CreateVehicleDto dto);
    Task UpdateVehicleAsync(int id, UpdateVehicleDto dto);
    Task<string> UploadVehicleImageAsync(int id, UploadVehicleImageDto dto);
    Task DeleteVehicleAsync(int id);
    Task DeactivateVehicleAsync(int id);
}
