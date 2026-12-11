using FluentValidation;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Vehicles;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Core.Storage;
using System.Transactions;

namespace SafeDrive.Infra.Service;

public class VehicleService(IVehicleRepository vehicleRepo,
    IValidator<CreateVehicleDto> createValidator,
    IValidator<UpdateVehicleDto> updateValidator,
    IValidator<UploadVehicleImageDto> imageValidator,
    IImageService imageService, IValidator<VehicleFilterDto> filterValidator) : IVehicleService
{
    public async Task<PagedResultDto<VehicleResponseDto>> GetVehiclesAsync(
    VehicleFilterDto filter)
    {
        await filterValidator.ValidateAndThrowAsync(filter);

        var page = await vehicleRepo.GetPagedAsync(filter);
        return new PagedResultDto<VehicleResponseDto>(
            page.Items.Select(vehicle => vehicle.ToDto()).ToList(),
            page.TotalCount, page.PageNumber, page.PageSize);
    }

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

    public async Task<string> UploadVehicleImageAsync(
     int id, UploadVehicleImageDto dto)
    {
        await imageValidator.ValidateAndThrowAsync(dto);

        var vehicle = await vehicleRepo.GetByIdAsync(id)
            ?? throw new NotFoundException(
                $"Vehicle {id} was not found.");

        var previousPhotoUrl = vehicle.PhotoUrl;

        var newPhotoUrl = imageService.CreateVehicleImageUrl(dto.FileName!);

        // The Database update runs first; the file is written before SQL commit.
        using (var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            vehicle.PhotoUrl = newPhotoUrl;
            await vehicleRepo.UpdateAsync(vehicle);
            await imageService.SaveVehicleImageAtUrlAsync(
                dto.Content!, newPhotoUrl, dto.Length);
            transaction.Complete();
        }

        if (!string.IsNullOrEmpty(previousPhotoUrl) &&
            previousPhotoUrl.StartsWith(
                "/images/vehicles/", StringComparison.Ordinal))
        {
            imageService.DeleteVehicleImage(previousPhotoUrl);
        }

        return newPhotoUrl;
    }

    public async Task DeleteVehicleAsync(int id)
    {
        var vehicle = await vehicleRepo.GetByIdAsync(id)
            ?? throw new NotFoundException(
                $"Vehicle {id} was not found.");

        if (await vehicleRepo.HasTripsAsync(id))
        {
            throw new ConflictException(
                $"Vehicle {id} has associated trips. " +
                "Deactivate the vehicle instead of deleting it.");
        }

        var photoUrl = vehicle.PhotoUrl;

        await vehicleRepo.DeleteAsync(vehicle);

        if (!string.IsNullOrEmpty(photoUrl) &&
            photoUrl.StartsWith(
                "/images/vehicles/", StringComparison.Ordinal))
        {
            imageService.DeleteVehicleImage(photoUrl);
        }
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
