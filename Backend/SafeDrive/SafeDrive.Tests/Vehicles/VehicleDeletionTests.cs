using FluentValidation;
using Moq;
using SafeDrive.Core.DTOs.Vehicles;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Storage;
using SafeDrive.Infra.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Tests.Vehicles;

public class VehicleDeletionTests
{
    private readonly Mock<IVehicleRepository> _repo = new();
    private readonly Mock<IImageService> _images = new();

    private VehicleService CreateService() => new(
        _repo.Object,
        new InlineValidator<CreateVehicleDto>(),
        new InlineValidator<UpdateVehicleDto>(),
        new InlineValidator<UploadVehicleImageDto>(),
        _images.Object,
        new InlineValidator<VehicleFilterDto>());

    [Fact]
    public async Task DeleteVehicle_NotFound_ThrowsNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync((Vehicle?)null);

        var service = CreateService();

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.DeleteVehicleAsync(1));

        _repo.Verify(
            r => r.DeleteAsync(It.IsAny<Vehicle>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteVehicle_HasTrips_ThrowsConflict()
    {
        var vehicle = new Vehicle { Id = 1 };

        _repo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(vehicle);

        _repo.Setup(r => r.HasTripsAsync(1))
            .ReturnsAsync(true);

        var service = CreateService();

        await Assert.ThrowsAsync<ConflictException>(
            () => service.DeleteVehicleAsync(1));

        _repo.Verify(
            r => r.DeleteAsync(It.IsAny<Vehicle>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteVehicle_NoTrips_DeletesSuccessfully()
    {
        var vehicle = new Vehicle { Id = 1 };

        _repo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(vehicle);

        _repo.Setup(r => r.HasTripsAsync(1))
            .ReturnsAsync(false);

        _repo.Setup(r => r.DeleteAsync(vehicle))
            .Returns(Task.CompletedTask);

        var service = CreateService();

        await service.DeleteVehicleAsync(1);

        _repo.Verify(
            r => r.DeleteAsync(vehicle),
            Times.Once);
    }
}
