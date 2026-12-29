using FluentValidation;
using Moq;
using SafeDrive.Core.DTOs.Vehicles;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Storage;
using SafeDrive.Core.Validators;
using SafeDrive.Infra.Service;
using SafeDrive.Infra.Storage;

namespace SafeDrive.Tests.Vehicles;

public class VehicleImageTests
{
    private readonly Mock<IVehicleRepository> _repo = new();
    private readonly Mock<IImageService> _images = new();

    private VehicleService CreateService() => new(
        _repo.Object,
        new InlineValidator<CreateVehicleDto>(),
        new InlineValidator<UpdateVehicleDto>(),
        new UploadVehicleImageDtoValidator(),
        _images.Object,
        new InlineValidator<VehicleFilterDto>());

    private static UploadVehicleImageDto MakeUpload(string name = "vehicle.jpg") =>
        new(new MemoryStream([1, 2, 3]), name, 3);

    [Fact]
    public async Task UploadImage_Valid_UpdatesPhotoUrl()
    {
        var vehicle = new Vehicle { Id = 7, PhotoUrl = null };
        _repo.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(vehicle);
        _images
     .Setup(i => i.CreateVehicleImageUrl("vehicle.jpg"))
     .Returns("/images/vehicles/new.jpg");

        _images
            .Setup(i => i.SaveVehicleImageAtUrlAsync(
                It.IsAny<Stream>(),
                "/images/vehicles/new.jpg",
                3))
            .Returns(Task.CompletedTask);
        _repo.Setup(r => r.UpdateAsync(vehicle)).Returns(Task.CompletedTask);

        var result = await CreateService().UploadVehicleImageAsync(7, MakeUpload());

        Assert.Equal("/images/vehicles/new.jpg", result);
        Assert.Equal(result, vehicle.PhotoUrl);
        _repo.Verify(r => r.UpdateAsync(vehicle), Times.Once);
        _images.Verify(i => i.DeleteVehicleImage(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task UploadImage_ReplacesOldImage()
    {
        var vehicle = new Vehicle { Id = 7, PhotoUrl = "/images/vehicles/old.jpg" };
        _repo.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(vehicle);
        _images
     .Setup(i => i.CreateVehicleImageUrl("vehicle.jpg"))
     .Returns("/images/vehicles/new.jpg");

        _images
            .Setup(i => i.SaveVehicleImageAtUrlAsync(
                It.IsAny<Stream>(),
                "/images/vehicles/new.jpg",
                3))
            .Returns(Task.CompletedTask);
        _repo.Setup(r => r.UpdateAsync(vehicle)).Returns(Task.CompletedTask);

        await CreateService().UploadVehicleImageAsync(7, MakeUpload());

        _images.Verify(i => i.DeleteVehicleImage("/images/vehicles/old.jpg"), Times.Once);
    }

    [Fact]
    public async Task UploadImage_NoVehicle_ThrowsNotFoundWithoutSaving()
    {
        _repo.Setup(r => r.GetByIdAsync(7)).ReturnsAsync((Vehicle?)null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateService().UploadVehicleImageAsync(7, MakeUpload()));

        _images.Verify(
      i => i.CreateVehicleImageUrl(It.IsAny<string>()),
      Times.Never);

        _images.Verify(
            i => i.SaveVehicleImageAtUrlAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<long>()),
            Times.Never);
    }


    [Theory]
    [InlineData("vehicle.exe", 3)]
    [InlineData("vehicle.jpg", 0)]
    [InlineData("vehicle.jpg", 2 * 1024 * 1024 + 1)]
    public async Task Storage_InvalidInput_ThrowsInvalidFile(
        string name, long length)
    {
        var storage = new ProfileImageStorage(Path.GetTempPath());

        using var stream = new MemoryStream([1, 2, 3]);

        await Assert.ThrowsAsync<InvalidFileException>(
            () => storage.SaveVehicleImageAsync(
                stream, name, length));
    }


    [Fact]
    public async Task UploadImage_NoFile_ThrowsValidation()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => CreateService().UploadVehicleImageAsync(
                7, new UploadVehicleImageDto(null, null, 0)));
    }

    [Fact]
    public async Task UploadImage_DatabaseUpdateFails_OldImageRemains()
    {
        var vehicle = new Vehicle { Id = 7, PhotoUrl = "/images/vehicles/old.jpg" };
        _repo.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(vehicle);
        _images.Setup(i => i.SaveVehicleImageAsync(
            It.IsAny<Stream>(), "vehicle.jpg", 3))
            .ReturnsAsync("/images/vehicles/new.jpg");
        _repo.Setup(r => r.UpdateAsync(vehicle))
            .ThrowsAsync(new InvalidOperationException("DB unavailable"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().UploadVehicleImageAsync(7, MakeUpload()));

        _images.Verify(i => i.DeleteVehicleImage("/images/vehicles/old.jpg"), Times.Never);
    }

    [Fact]
    public async Task DeleteVehicle_WithImage_RemovesImage()
    {
        var vehicle = new Vehicle { Id = 7, PhotoUrl = "/images/vehicles/old.jpg" };
        _repo.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(vehicle);
        _repo.Setup(r => r.HasTripsAsync(7)).ReturnsAsync(false);
        _repo.Setup(r => r.DeleteAsync(vehicle)).Returns(Task.CompletedTask);

        await CreateService().DeleteVehicleAsync(7);

        _repo.Verify(r => r.DeleteAsync(vehicle), Times.Once);
        _images.Verify(i => i.DeleteVehicleImage("/images/vehicles/old.jpg"), Times.Once);
    }

    [Fact]
    public async Task DeleteVehicle_WithTrips_DoesNotDeleteImage()
    {
        var vehicle = new Vehicle { Id = 7, PhotoUrl = "/images/vehicles/old.jpg" };
        _repo.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(vehicle);
        _repo.Setup(r => r.HasTripsAsync(7)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(
            () => CreateService().DeleteVehicleAsync(7));

        _images.Verify(i => i.DeleteVehicleImage(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task DeactivateVehicle_DoesNotDeleteImage()
    {
        var vehicle = new Vehicle { Id = 7, IsActive = true, PhotoUrl = "/images/vehicles/old.jpg" };
        _repo.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(vehicle);
        _repo.Setup(r => r.HasInProgressTripsAsync(7)).ReturnsAsync(false);
        _repo.Setup(r => r.UpdateAsync(vehicle)).Returns(Task.CompletedTask);

        await CreateService().DeactivateVehicleAsync(7);

        _images.Verify(i => i.DeleteVehicleImage(It.IsAny<string>()), Times.Never);
        Assert.False(vehicle.IsActive);
    }

    [Fact]
    public async Task Storage_InvalidExtension_ThrowsInvalidFile()
    {
        var storage = new ProfileImageStorage(Path.GetTempPath());
        using var stream = new MemoryStream([1, 2, 3]);

        await Assert.ThrowsAsync<InvalidFileException>(
            () => storage.SaveVehicleImageAsync(stream, "script.exe", 3));
    }
}
