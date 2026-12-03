using FluentValidation;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Vehicles;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service;

public class VehicleService(IVehicleRepository vehicleRepo,
    IValidator<CreateVehicleDto> createValidator,
    IValidator<UpdateVehicleDto> updateValidator) : IVehicleService
{
    public Task<PagedResultDto<VehicleResponseDto>> GetVehiclesAsync(VehicleFilterDto filter) =>
        vehicleRepo.GetPagedAsync(filter);

    public async Task<VehicleResponseDto> GetVehicleByIdAsync(int id)
    {
        var vehicle = await vehicleRepo.GetByIdAsync(id)
            ?? throw new NotFoundException($"Vehicle {id} was not found.");

        return vehicle.ToDto();
    }

    public async Task<VehicleResponseDto> CreateVehicleAsync(CreateVehicleDto dto)
    {
        await createValidator.ValidateAndThrowAsync(dto);

        if (await vehicleRepo.ExistsByPlateAsync(
            dto.PlateNumber.Trim()))
        {
            throw new ConflictException(
                $"Plate number '{dto.PlateNumber}' is already registered.");
        }

        var vehicle = dto.ToEntity();

        var created = await vehicleRepo.AddAsync(vehicle);

        return created.ToDto();
    }

    public async Task UpdateVehicleAsync(int id, UpdateVehicleDto dto)
    {
        await updateValidator.ValidateAndThrowAsync(dto);

        var vehicle = await vehicleRepo.GetByIdAsync(id)
            ?? throw new NotFoundException($"Vehicle {id} was not found.");

        if (await vehicleRepo.ExistsByPlateAsync(dto.PlateNumber, excludeId: id))
            throw new ConflictException($"Plate number '{dto.PlateNumber}' is already in use.");

        if (!dto.IsActive &&
        await vehicleRepo.HasInProgressTripsAsync(id))
        {
            throw new ConflictException(
                $"Vehicle {id} has an active trip. " +
                "End the trip before deactivating the vehicle.");
        }

        vehicle.ApplyUpdate(dto);
        await vehicleRepo.UpdateAsync(vehicle);
    }

    public async Task UpdateVehiclePhotoAsync(int id, string photoUrl)
    {
        var vehicle = await vehicleRepo.GetByIdAsync(id)
            ?? throw new NotFoundException($"Vehicle {id} was not found.");

        vehicle.PhotoUrl = photoUrl;
        await vehicleRepo.UpdateAsync(vehicle);
    }

    public async Task DeleteVehicleAsync(int id)
    {
        var vehicle = await vehicleRepo.GetByIdAsync(id)
            ?? throw new NotFoundException($"Vehicle {id} was not found.");

        if (await vehicleRepo.HasTripsAsync(id))
        {
            throw new ConflictException(
                $"Vehicle {id} has associated trips. " +
                "Deactivate the vehicle instead of deleting it.");
        }

        await vehicleRepo.DeleteAsync(vehicle);
    }

    public async Task DeactivateVehicleAsync(int id)
    {
        var vehicle = await vehicleRepo.GetByIdAsync(id)
            ?? throw new NotFoundException(
                $"Vehicle {id} was not found.");

        if (!vehicle.IsActive)
            return;

        if (await vehicleRepo.HasInProgressTripsAsync(id))
        {
            throw new ConflictException(
                $"Vehicle {id} has an active trip. " +
                "End the trip before deactivating the vehicle.");
        }

        vehicle.IsActive = false;

        await vehicleRepo.UpdateAsync(vehicle);
    }

}