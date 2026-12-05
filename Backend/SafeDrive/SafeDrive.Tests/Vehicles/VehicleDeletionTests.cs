using FluentValidation;
using Moq;
using SafeDrive.Core.DTOs.Vehicles;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Tests.Vehicles;

public class VehicleDeletionTests
{
    private readonly Mock<IVehicleRepository> _repo = new();

    private VehicleService CreateService() => new(
        _repo.Object,
        new InlineValidator<CreateVehicleDto>(),
        new InlineValidator<UpdateVehicleDto>());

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

    [Fact]
    public async Task DeactivateVehicle_NoActiveTrips_Succeeds()
    {
        var vehicle = new Vehicle
        {
            Id = 1,
            IsActive = true
        };

        _repo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(vehicle);

        _repo.Setup(r => r.HasInProgressTripsAsync(1))
            .ReturnsAsync(false);

        var service = CreateService();

        await service.DeactivateVehicleAsync(1);

        Assert.False(vehicle.IsActive);

        _repo.Verify(
            r => r.UpdateAsync(vehicle),
            Times.Once);
    }

    [Fact]
    public async Task DeactivateVehicle_ActiveTrip_ThrowsConflict()
    {
        var vehicle = new Vehicle
        {
            Id = 1,
            IsActive = true
        };

        _repo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(vehicle);

        _repo.Setup(r => r.HasInProgressTripsAsync(1))
            .ReturnsAsync(true);

        var service = CreateService();

        await Assert.ThrowsAsync<ConflictException>(
            () => service.DeactivateVehicleAsync(1));

        Assert.True(vehicle.IsActive);

        _repo.Verify(
            r => r.UpdateAsync(It.IsAny<Vehicle>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateVehicle_CannotDeactivate_WithActiveTrip()
    {
        var vehicle = new Vehicle
        {
            Id = 1,
            PlateNumber = "12345",
            IsActive = true
        };

        var dto = new UpdateVehicleDto(
            "12345",
            "Toyota",
            VehicleType.Car,
            2023,
            null,
            false);

        _repo.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(vehicle);

        _repo.Setup(r => r.HasInProgressTripsAsync(1))
            .ReturnsAsync(true);

        var service = CreateService();

        await Assert.ThrowsAsync<ConflictException>(
            () => service.UpdateVehicleAsync(1, dto));

        Assert.True(vehicle.IsActive);

        _repo.Verify(
            r => r.UpdateAsync(It.IsAny<Vehicle>()),
            Times.Never);
    }

}