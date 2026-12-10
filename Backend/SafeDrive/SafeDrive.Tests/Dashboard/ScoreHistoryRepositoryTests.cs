using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Repository;

namespace SafeDrive.Tests.Dashboard;

public class ScoreHistoryRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _context;
    private readonly ScoreHistoryRepository _repository;

    public ScoreHistoryRepositoryTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();

        var driverRole = new Role { Id = 1, Name = UserRoles.Driver };
        _context.Roles.Add(driverRole);
        _context.Users.AddRange(
            CreateDriver(1, "driver1@safedrive.test"),
            CreateDriver(2, "driver2@safedrive.test"));
        _context.SaveChanges();

        _repository = new ScoreHistoryRepository(_context);
    }

    [Fact]
    public async Task AddAndGetByDriverAndDate_NormalizesUtcDateAndRetrievesEntry()
    {
        var history = new DriverScoreHistory
        {
            DriverId = 1,
            Date = new DateTime(2026, 12, 8, 16, 45, 0, DateTimeKind.Utc),
            Score = 88.5m,
            RiskLevel = RiskLevel.Low
        };

        await _repository.AddAsync(history);

        var loaded = await _repository.GetByDriverAndDateAsync(
            1,
            new DateTime(2026, 12, 8, 22, 10, 0, DateTimeKind.Utc));

        Assert.NotNull(loaded);
        Assert.Equal(new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc), loaded!.Date);
        Assert.Equal(88.5m, loaded.Score);
        Assert.Equal(RiskLevel.Low, loaded.RiskLevel);
    }

    [Fact]
    public async Task UpdateAsync_PersistsUpdatedScoreAndRiskLevel()
    {
        var history = new DriverScoreHistory
        {
            DriverId = 1,
            Date = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc),
            Score = 75m,
            RiskLevel = RiskLevel.Medium
        };

        await _repository.AddAsync(history);
        _context.ChangeTracker.Clear();

        history.Score = 54m;
        history.RiskLevel = RiskLevel.High;
        await _repository.UpdateAsync(history);

        _context.ChangeTracker.Clear();
        var updated = await _repository.GetByDriverAndDateAsync(1, new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc));

        Assert.NotNull(updated);
        Assert.Equal(54m, updated!.Score);
        Assert.Equal(RiskLevel.High, updated.RiskLevel);
    }

    [Fact]
    public async Task GetByDriverIdAsync_FiltersByDriverAndDateRange_OrderedChronologically()
    {
        await _repository.AddAsync(CreateHistory(1, new DateTime(2026, 10, 17, 0, 0, 0, DateTimeKind.Utc), 70m)); // before
        await _repository.AddAsync(CreateHistory(1, new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), 85m));  // in range
        await _repository.AddAsync(CreateHistory(1, new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc), 78m)); // in range
        await _repository.AddAsync(CreateHistory(2, new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc), 60m)); // other driver
        await _repository.AddAsync(CreateHistory(1, new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), 95m)); // after

        var result = await _repository.GetByDriverIdAsync(
            1,
            new DateTime(2026, 10, 18, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal(2, result.Count);
        Assert.All(result, h => Assert.Equal(1, h.DriverId));
        Assert.Equal(new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc), result[0].Date);
        Assert.Equal(new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), result[1].Date);
    }

    [Fact]
    public async Task GetByDateRangeAsync_ReturnsAllDriversInRange_OrderedByDateThenDriver()
    {
        await _repository.AddAsync(CreateHistory(2, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), 65m));
        await _repository.AddAsync(CreateHistory(1, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), 90m));
        await _repository.AddAsync(CreateHistory(1, new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc), 82m));
        await _repository.AddAsync(CreateHistory(2, new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc), 50m)); // outside

        var result = await _repository.GetByDateRangeAsync(
            new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal(3, result.Count);
        Assert.Equal((new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc), 1), (result[0].Date, result[0].DriverId));
        Assert.Equal((new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), 1), (result[1].Date, result[1].DriverId));
        Assert.Equal((new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), 2), (result[2].Date, result[2].DriverId));
    }

    [Fact]
    public async Task GetByDriverIdAsync_InvalidDriverId_ThrowsArgumentOutOfRange()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _repository.GetByDriverIdAsync(0, DateTime.UtcNow.AddDays(-7), DateTime.UtcNow));
    }

    private static User CreateDriver(int id, string email) => new()
    {
        Id = id,
        RoleId = 1,
        FullName = $"Driver {id}",
        Email = email,
        PhoneNumber = $"+96279000000{id}",
        PasswordHash = "hash",
        IsActive = true
    };

    private static DriverScoreHistory CreateHistory(int driverId, DateTime date, decimal score) => new()
    {
        DriverId = driverId,
        Date = date,
        Score = score,
        RiskLevel = score >= 80m ? RiskLevel.Low : score >= 60m ? RiskLevel.Medium : RiskLevel.High
    };

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
