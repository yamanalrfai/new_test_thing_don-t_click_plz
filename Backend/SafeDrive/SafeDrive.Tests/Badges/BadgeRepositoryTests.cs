using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Repository;

namespace SafeDrive.Tests.Badges;

public sealed class BadgeRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _context;
    private readonly BadgeRepository _badgeRepository;
    private readonly DriverBadgeRepository _driverBadgeRepository;

    public BadgeRepositoryTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();

        _context.Roles.Add(new Role { Id = 1, Name = UserRoles.Driver });
        _context.Users.AddRange(
            CreateDriver(1, "driver1@safedrive.test"),
            CreateDriver(2, "driver2@safedrive.test"));
        _context.SaveChanges();

        _badgeRepository = new BadgeRepository(_context);
        _driverBadgeRepository = new DriverBadgeRepository(_context);
    }

    [Fact]
    public async Task BadgeRepository_AddAndRetrieve_PersistsAndQueriesByNameAndId()
    {
        var added = await _badgeRepository.AddAsync(new Badge
        {
            Name = BadgeNames.SmoothDriver,
            Description = "Zero harsh braking in a week.",
            Icon = "shield-check"
        });

        Assert.True(added.Id > 0);

        var byId = await _badgeRepository.GetByIdAsync(added.Id);
        var byName = await _badgeRepository.GetByNameAsync("  Smooth Driver  ");
        var all = await _badgeRepository.GetAllAsync();

        Assert.NotNull(byId);
        Assert.Equal(BadgeNames.SmoothDriver, byId!.Name);
        Assert.NotNull(byName);
        Assert.Equal(added.Id, byName!.Id);
        Assert.Single(all);
    }

    [Fact]
    public async Task BadgeRepository_DuplicateName_ThrowsDbUpdateExceptionAndDetachesEntity()
    {
        await _badgeRepository.AddAsync(new Badge
        {
            Name = BadgeNames.CleanMonth,
            Description = "Score 90+ for 30 days.",
            Icon = "award"
        });

        var duplicate = new Badge
        {
            Name = BadgeNames.CleanMonth,
            Description = "Duplicate",
            Icon = "award"
        };

        await Assert.ThrowsAsync<DbUpdateException>(() => _badgeRepository.AddAsync(duplicate));
        Assert.Equal(EntityState.Detached, _context.Entry(duplicate).State);
    }

    [Fact]
    public async Task DriverBadgeRepository_AddAndQuery_NormalizesUtcAndLoadsNavigationProperties()
    {
        var badge = await _badgeRepository.AddAsync(new Badge
        {
            Name = BadgeNames.SmoothDriver,
            Description = "Zero harsh braking in a week.",
            Icon = "shield-check"
        });

        var older = await _driverBadgeRepository.AddAsync(new DriverBadge
        {
            DriverId = 1,
            BadgeId = badge.Id,
            AwardPeriod = " 2026-W50 ",
            EarnedAt = new DateTime(2026, 12, 11, 0, 5, 0, DateTimeKind.Unspecified)
        });

        var newer = await _driverBadgeRepository.AddAsync(new DriverBadge
        {
            DriverId = 1,
            BadgeId = badge.Id,
            AwardPeriod = "2026-W51",
            EarnedAt = new DateTime(2026, 12, 18, 0, 5, 0, DateTimeKind.Utc)
        });

        Assert.Equal(DateTimeKind.Utc, older.EarnedAt.Kind);
        Assert.Equal("2026-W50", older.AwardPeriod);

        var driverBadges = await _driverBadgeRepository.GetByDriverIdAsync(1);

        Assert.Equal(2, driverBadges.Count);
        Assert.Equal(newer.Id, driverBadges[0].Id);
        Assert.Equal(older.Id, driverBadges[1].Id);
        Assert.Equal(BadgeNames.SmoothDriver, driverBadges[0].Badge.Name);
        Assert.Equal("Driver 1", driverBadges[0].Driver.FullName);

        Assert.True(await _driverBadgeRepository.ExistsAsync(1, badge.Id, "2026-W51"));
        Assert.False(await _driverBadgeRepository.ExistsAsync(2, badge.Id, "2026-W51"));

        var periodAwards = await _driverBadgeRepository.GetByBadgeAndPeriodAsync(badge.Id, "2026-W51");
        Assert.Single(periodAwards);
        Assert.Equal(1, periodAwards[0].DriverId);
    }

    [Fact]
    public async Task DriverBadgeRepository_DuplicateDriverBadgeAndPeriod_ThrowsDbUpdateExceptionAndDetaches()
    {
        var badge = await _badgeRepository.AddAsync(new Badge
        {
            Name = BadgeNames.MostImproved,
            Description = "Highest score improvement this month.",
            Icon = "trending-up"
        });

        await _driverBadgeRepository.AddAsync(new DriverBadge
        {
            DriverId = 1,
            BadgeId = badge.Id,
            AwardPeriod = "2026-12",
            EarnedAt = new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc)
        });

        var duplicate = new DriverBadge
        {
            DriverId = 1,
            BadgeId = badge.Id,
            AwardPeriod = "2026-12",
            EarnedAt = new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc)
        };

        await Assert.ThrowsAsync<DbUpdateException>(() => _driverBadgeRepository.AddAsync(duplicate));
        Assert.Equal(EntityState.Detached, _context.Entry(duplicate).State);

        // Different driver for same badge and period is allowed by DB schema
        var otherDriverAward = await _driverBadgeRepository.AddAsync(new DriverBadge
        {
            DriverId = 2,
            BadgeId = badge.Id,
            AwardPeriod = "2026-12",
            EarnedAt = new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc)
        });
        Assert.True(otherDriverAward.Id > 0);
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

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
