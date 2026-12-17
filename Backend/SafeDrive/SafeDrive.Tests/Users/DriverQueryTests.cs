using FluentValidation;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Security;
using SafeDrive.Core.Validators;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Repository;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.Users;

public class DriverQueryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly UserRepository _repository;

    public DriverQueryTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);

        // Create only the tables used by these tests. Do not call EnsureCreated:
        // the project's AppDbContext has separate development demo seeding.
        _db.Database.ExecuteSqlRaw("""
            CREATE TABLE "Roles" (
                "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
                "Name" TEXT NOT NULL
            );
            """);

        _db.Database.ExecuteSqlRaw("""
            CREATE TABLE "Users" (
                "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
                "RoleId" INTEGER NOT NULL,
                "FullName" TEXT NOT NULL,
                "Email" TEXT NOT NULL,
                "PhoneNumber" TEXT NOT NULL,
                "PasswordHash" TEXT NOT NULL,
                "LicenceNumber" TEXT NULL,
                "ImageURL" TEXT NULL,
                "JoinedAt" TEXT NULL,
                "CurrentScore" TEXT NULL,
                "RiskLevel" TEXT NOT NULL,
                "IsActive" INTEGER NOT NULL,
                "MustChangePassword" INTEGER NOT NULL,
                "TokenVersion" INTEGER NOT NULL DEFAULT 0,
                "Status" INTEGER NOT NULL,
                FOREIGN KEY ("RoleId") REFERENCES "Roles" ("Id")
            );
            """);

        var admin = new Role { Name = UserRoles.Admin };
        var manager = new Role { Name = UserRoles.SafetyManger };
        var driver = new Role { Name = UserRoles.Driver };
        _db.Roles.AddRange(admin, manager, driver);
        _db.SaveChanges();

        _db.Users.AddRange(
            MakeUser("Ahmad Ali", "ahmad1@example.com", driver, 90m, RiskLevel.Low),
            MakeUser("Ahmad Ali", "ahmad2@example.com", driver, 55m, RiskLevel.High, false),
            MakeUser("Basma Saleh", "basma@example.com", driver, 75m, RiskLevel.Medium),
            MakeUser("Dina Omar", "dina@example.com", driver, null, RiskLevel.NoData),
            MakeUser("Faris Hamdan", "faris@example.com", driver, null, RiskLevel.NoData, false),
            MakeUser("Omar Saeed", "omar@example.com", driver, 75m, RiskLevel.Medium),
            MakeUser("Sara Mohsen", "sara@example.com", driver, 95m, RiskLevel.Low),
            MakeUser("Ahmad Admin", "admin@example.com", admin, 99m, RiskLevel.Low),
            MakeUser("Ahmad Manager", "manager@example.com", manager, 30m, RiskLevel.High)
        );
        _db.SaveChanges();

        _repository = new UserRepository(_db);
    }

    private static User MakeUser(
        string name, string email, Role role, decimal? score,
        RiskLevel risk, bool active = true) => new()
        {
            FullName = name,
            Email = email,
            PhoneNumber = "0790000000",
            PasswordHash = "test-only-hash",
            Role = role,
            RoleId = role.Id,
            CurrentScore = score,
            RiskLevel = risk,
            IsActive = active,
            Status = active ? UserStatus.Active : UserStatus.Deactive,
            MustChangePassword = false,
            JoinedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

    private static DriverFilterDto Filter(
        string? search = null,
        RiskLevel? risk = null,
        string? sortBy = "FullName",
        string? direction = "asc",
        int page = 1,
        int pageSize = 10) =>
        new(search, risk, sortBy, direction, page, pageSize);

    [Fact]
    public async Task Pagination_FirstPage_HasCorrectItemsAndMetadata()
    {
        var result = await _repository.GetPagedDriversAsync(Filter(pageSize: 2));

        Assert.Equal(7, result.TotalCount);
        Assert.Equal(4, result.TotalPages);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(new[] { "Ahmad Ali", "Ahmad Ali" },
            result.Items.Select(d => d.FullName));
    }

    [Fact]
    public async Task Pagination_SecondPage_ReturnsNextTwoDrivers()
    {
        var result = await _repository.GetPagedDriversAsync(Filter(page: 2, pageSize: 2));

        Assert.Equal(new[] { "Basma Saleh", "Dina Omar" },
            result.Items.Select(d => d.FullName));
    }

    [Fact]
    public async Task Pagination_AfterLastPage_IsEmptyWithCorrectCount()
    {
        var result = await _repository.GetPagedDriversAsync(Filter(page: 20, pageSize: 2));

        Assert.Empty(result.Items);
        Assert.Equal(7, result.TotalCount);
        Assert.Equal(4, result.TotalPages);
    }

    [Fact]
    public async Task OnlyDrivers_AreReturned_EvenWhenOtherRolesMatchSearch()
    {
        var result = await _repository.GetPagedDriversAsync(Filter(search: "Ahmad"));

        Assert.Equal(2, result.TotalCount);
        Assert.All(result.Items, d => Assert.Equal("Ahmad Ali", d.FullName));
    }

    [Fact]
    public async Task Search_IsCaseInsensitiveAndTrimsWhitespace()
    {
        var result = await _repository.GetPagedDriversAsync(Filter(search: "  aHmAd  "));

        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task Search_NoMatch_ReturnsEmptyItemsAndZeroPages()
    {
        var result = await _repository.GetPagedDriversAsync(Filter(search: "missing"));

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(0, result.TotalPages);
    }

    [Theory]
    [InlineData(RiskLevel.Low, 2)]
    [InlineData(RiskLevel.Medium, 2)]
    [InlineData(RiskLevel.High, 1)]
    [InlineData(RiskLevel.NoData, 2)]
    public async Task RiskLevelFilter_ReturnsCorrectDrivers(RiskLevel risk, int count)
    {
        var result = await _repository.GetPagedDriversAsync(Filter(risk: risk));

        Assert.Equal(count, result.TotalCount);
        Assert.All(result.Items, d => Assert.Equal(risk, d.RiskLevel));
    }

    [Fact]
    public async Task CombinedSearchAndRisk_FilterBeforePagination()
    {
        var result = await _repository.GetPagedDriversAsync(Filter(
            search: "  OMAR  ", risk: RiskLevel.Medium, pageSize: 1));

        Assert.Single(result.Items);
        Assert.Equal("Omar Saeed", result.Items[0].FullName);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(1, result.TotalPages);
    }

    [Fact]
    public async Task SortByNameDescending_ReturnsReverseAlphabeticalOrder()
    {
        var result = await _repository.GetPagedDriversAsync(Filter(direction: "desc"));

        Assert.Equal("Sara Mohsen", result.Items[0].FullName);
        Assert.Equal("Omar Saeed", result.Items[1].FullName);
    }

    [Fact]
    public async Task SortByName_WithTies_UsesIdAcrossPages()
    {
        var expectedIds = await _db.Users
            .Where(u => u.FullName == "Ahmad Ali")
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .ToListAsync();

        var first = await _repository.GetPagedDriversAsync(
            Filter(search: "Ahmad", pageSize: 1));
        var second = await _repository.GetPagedDriversAsync(
            Filter(search: "Ahmad", page: 2, pageSize: 1));

        Assert.Equal(expectedIds, first.Items.Concat(second.Items).Select(d => d.Id));
    }

    [Fact]
    public async Task SortByScoreAscending_PutsNullsLast()
    {
        var result = await _repository.GetPagedDriversAsync(
            Filter(sortBy: "CurrentScore", direction: "asc"));

        Assert.Equal(new decimal?[] { 55m, 75m, 75m, 90m, 95m, null, null },
            result.Items.Select(d => d.CurrentScore));
    }

    [Fact]
    public async Task SortByScoreDescending_PutsNullsLast()
    {
        var result = await _repository.GetPagedDriversAsync(
            Filter(sortBy: "CurrentScore", direction: "desc"));

        Assert.Equal(new decimal?[] { 95m, 90m, 75m, 75m, 55m, null, null },
            result.Items.Select(d => d.CurrentScore));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Validator_RejectsInvalidPagination(int page, int pageSize)
    {
        var result = new DriverFilterDtoValidator().Validate(
            Filter(page: page, pageSize: pageSize));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("JoinedAt", "asc")]
    [InlineData("FullName", "sideways")]
    public void Validator_RejectsInvalidSorting(string sortBy, string direction)
    {
        var result = new DriverFilterDtoValidator().Validate(
            Filter(sortBy: sortBy, direction: direction));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validator_RejectsUndefinedRiskLevel()
    {
        var result = new DriverFilterDtoValidator().Validate(
            Filter(risk: (RiskLevel)999));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Service_InvalidFilter_DoesNotCallRepository()
    {
        var repo = new Mock<IUserRepository>();
        var service = MakeService(repo.Object);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.GetPagedDriversAsync(Filter(pageSize: 0)));

        repo.Verify(r => r.GetPagedDriversAsync(It.IsAny<DriverFilterDto>()), Times.Never);
    }

    [Fact]
    public async Task Service_ValidFilter_ForwardsToRepository()
    {
        var repo = new Mock<IUserRepository>();
        var filter = Filter(risk: RiskLevel.Low);
        var expected = new PagedResultDto<User>([], 0, 1, 10);
        repo.Setup(r => r.GetPagedDriversAsync(filter)).ReturnsAsync(expected);

        var result = await MakeService(repo.Object).GetPagedDriversAsync(filter);

        Assert.Equal(expected.TotalCount, result.TotalCount);
        Assert.Equal(expected.PageNumber, result.PageNumber);
        Assert.Empty(result.Items);
        repo.Verify(r => r.GetPagedDriversAsync(filter), Times.Once);
    }

    private static UserService MakeService(IUserRepository repository) => new(
        repository,
        new Mock<IRoleRepository>().Object,
        new Mock<IPasswordHasher>().Object,
        new InlineValidator<CreateUserRequestDto>(),
        new InlineValidator<EditUserRequestDto>(),
        new InlineValidator<ChangeUserRoleDto>(),
        new InlineValidator<ChangeUserStatusDto>(),
        new DriverFilterDtoValidator());

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
