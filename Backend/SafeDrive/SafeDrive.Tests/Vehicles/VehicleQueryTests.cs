using FluentValidation;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using SafeDrive.Core.DTOs.Vehicles;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Storage;
using SafeDrive.Core.Validators;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Repository;
using SafeDrive.Infra.Service;
using static SafeDrive.Core.Validators.UploadVehicleImageDtoValidator;

namespace SafeDrive.Tests.Vehicles;

public class VehicleQueryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly VehicleRepository _repo;

    public VehicleQueryTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);

        // Create only the table used by these tests. This avoids invoking
        // AppDbContext's application/demo seeding via EnsureCreated().
        _db.Database.ExecuteSqlRaw("""
            CREATE TABLE "Vehicles" (
                "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
                "PlateNumber" TEXT NOT NULL,
                "Model" TEXT NOT NULL,
                "Type" TEXT NOT NULL,
                "Year" INTEGER NOT NULL,
                "PhotoUrl" TEXT NULL,
                "IsActive" INTEGER NOT NULL
            );
            """);

        _db.Vehicles.AddRange(
            new SafeDrive.Core.Entities.Vehicle { PlateNumber = "CAR-003", Model = "Toyota", Type = VehicleType.Car, Year = 2022, IsActive = true },
            new SafeDrive.Core.Entities.Vehicle { PlateNumber = "CAR-001", Model = "Toyota", Type = VehicleType.Car, Year = 2024, IsActive = true },
            new SafeDrive.Core.Entities.Vehicle { PlateNumber = "CAR-002", Model = "Honda", Type = VehicleType.Car, Year = 2023, IsActive = false },
            new SafeDrive.Core.Entities.Vehicle { PlateNumber = "VAN-001", Model = "Ford", Type = VehicleType.Van, Year = 2021, IsActive = true },
            new SafeDrive.Core.Entities.Vehicle { PlateNumber = "TRK-001", Model = "Volvo", Type = VehicleType.Truck, Year = 2020, IsActive = false },
            new SafeDrive.Core.Entities.Vehicle { PlateNumber = "CAR-004", Model = "Toyota", Type = VehicleType.Car, Year = 2021, IsActive = false }
        );
        _db.SaveChanges();

        _repo = new VehicleRepository(_db);
    }

    private static VehicleFilterDto Filter(
        string? search = null,
        VehicleType? type = null,
        bool? active = null,
        string? sortBy = "PlateNumber",
        string? direction = "asc",
        int page = 1,
        int pageSize = 10)
        => new(search, type, active, sortBy, direction, page, pageSize);

    [Fact]
    public async Task Pagination_SecondPage_ReturnsCorrectItemsAndMetadata()
    {
        var result = await _repo.GetPagedAsync(Filter(page: 2, pageSize: 2));

        Assert.Equal(new[] { "CAR-003", "CAR-004" },
            result.Items.Select(v => v.PlateNumber));
        Assert.Equal(6, result.TotalCount);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task Pagination_BeyondLastPage_ReturnsEmptyItemsButKeepsCount()
    {
        var result = await _repo.GetPagedAsync(Filter(page: 10, pageSize: 2));

        Assert.Empty(result.Items);
        Assert.Equal(6, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task Search_NoMatches_ReturnsZeroCountAndPages()
    {
        var result = await _repo.GetPagedAsync(Filter(search: "NOT-FOUND"));

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(0, result.TotalPages);
    }

    [Fact]
    public async Task Search_ByPlateNumber_IgnoresCaseAndOuterSpaces()
    {
        var result = await _repo.GetPagedAsync(Filter(search: "  car-001  "));

        Assert.Single(result.Items);
        Assert.Equal("CAR-001", result.Items[0].PlateNumber);
    }

    [Fact]
    public async Task Search_ByModel_IgnoresCase()
    {
        var result = await _repo.GetPagedAsync(Filter(search: "tOyOtA"));

        Assert.Equal(3, result.TotalCount);
        Assert.All(result.Items, v => Assert.Equal("Toyota", v.Model));
    }

    [Fact]
    public async Task Filter_ByVehicleType_ReturnsOnlyCars()
    {
        var result = await _repo.GetPagedAsync(Filter(type: VehicleType.Car));

        Assert.Equal(4, result.TotalCount);
        Assert.All(result.Items, v => Assert.Equal(VehicleType.Car, v.Type));
    }

    [Fact]
    public async Task Filter_ByIsActive_ReturnsOnlyInactiveVehicles()
    {
        var result = await _repo.GetPagedAsync(Filter(active: false));

        Assert.Equal(3, result.TotalCount);
        Assert.All(result.Items, v => Assert.False(v.IsActive));
    }

    [Fact]
    public async Task CombinedFiltersAndSort_CountBeforePagination()
    {
        var result = await _repo.GetPagedAsync(Filter(
            search: " Toyota ",
            type: VehicleType.Car,
            active: true,
            sortBy: "Year",
            direction: "desc",
            pageSize: 1));

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.Single(result.Items);
        Assert.Equal("CAR-001", result.Items[0].PlateNumber);
    }

    [Fact]
    public async Task Sorting_ByYearDescending_ReturnsNewestFirst()
    {
        var result = await _repo.GetPagedAsync(Filter(sortBy: "Year", direction: "desc"));

        Assert.Equal(new[] { 2024, 2023, 2022, 2021, 2021, 2020 },
            result.Items.Select(v => v.Year));
    }

    [Fact]
    public async Task Sorting_EqualModelValues_KeepIdOrderAcrossPages()
    {
        var expectedIds = await _db.Vehicles
            .Where(v => v.Model == "Toyota")
            .OrderBy(v => v.Id)
            .Select(v => v.Id)
            .ToListAsync();

        var first = await _repo.GetPagedAsync(Filter(search: "Toyota", sortBy: "Model", page: 1, pageSize: 2));
        var second = await _repo.GetPagedAsync(Filter(search: "Toyota", sortBy: "Model", page: 2, pageSize: 2));

        Assert.Equal(expectedIds, first.Items.Concat(second.Items).Select(v => v.Id));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Validation_InvalidPagination_IsRejected(int page, int pageSize)
    {
        var validator = new VehicleFilterDtoValidator();
        var result = validator.Validate(Filter(page: page, pageSize: pageSize));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("unknown", "asc")]
    [InlineData("Model", "sideways")]
    public void Validation_InvalidSorting_IsRejected(string sortBy, string direction)
    {
        var validator = new VehicleFilterDtoValidator();
        var result = validator.Validate(Filter(sortBy: sortBy, direction: direction));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Service_InvalidFilter_DoesNotCallRepository()
    {
        var repo = new Mock<IVehicleRepository>();
        var images = new Mock<IImageService>();
        var service = new VehicleService(
            repo.Object,
            new InlineValidator<CreateVehicleDto>(),
            new InlineValidator<UpdateVehicleDto>(),
            new InlineValidator<UploadVehicleImageDto>(),
            images.Object,
            new VehicleFilterDtoValidator());

        await Assert.ThrowsAsync<ValidationException>(
            () => service.GetVehiclesAsync(Filter(pageSize: 0)));

        repo.Verify(r => r.GetPagedAsync(It.IsAny<VehicleFilterDto>()), Times.Never);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
