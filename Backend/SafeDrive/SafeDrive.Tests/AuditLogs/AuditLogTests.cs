using System.Reflection;
using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SafeDrive.API.Controllers;
using SafeDrive.API.Services;
using SafeDrive.Core.DTOs.AuditLogs;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Core.Validators;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Repository;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.AuditLogs;

public class AuditLogServiceTests
{
    private readonly Mock<IAuditLogRepository> _repo = new();
    private readonly Mock<ICurrentUserAccessor> _user = new();

    private AuditLogService Create() =>
        new(_repo.Object, _user.Object, NullLogger<AuditLogService>.Instance);

    [Fact]
    public async Task Log_RecordsAllFields_UsingTheCurrentUser()
    {
        _user.Setup(u => u.UserId).Returns(3);

        await Create().LogAsync("UserRoleChanged", "User", 9, "details");

        _repo.Verify(r => r.AddAsync(It.Is<AuditLog>(a =>
            a.UserId == 3 && a.Action == "UserRoleChanged" && a.EntityType == "User" &&
            a.EntityId == 9 && a.Details == "details" &&
            a.Timestamp.Kind == DateTimeKind.Utc)), Times.Once);
    }

    [Fact]
    public async Task Log_ExplicitUserWins()
    {
        _user.Setup(u => u.UserId).Returns(3);

        await Create().LogAsync("A", "E", 1, "d", userId: 5);

        _repo.Verify(r => r.AddAsync(It.Is<AuditLog>(a => a.UserId == 5)), Times.Once);
    }

    [Fact]
    public async Task Log_WhenSavingFails_DoesNotThrow()
    {
        _repo.Setup(r => r.AddAsync(It.IsAny<AuditLog>()))
            .ThrowsAsync(new InvalidOperationException("db down"));

        await Create().LogAsync("A", "E", 1, "d");
    }

    [Fact]
    public async Task Log_TruncatesLongDetails()
    {
        await Create().LogAsync("A", "E", 1, new string('x', 2500));

        _repo.Verify(r => r.AddAsync(It.Is<AuditLog>(a => a.Details.Length == 2000)), Times.Once);
    }

    [Fact]
    public async Task GetById_Missing_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => Create().GetByIdAsync(404));

    [Fact]
    public async Task GetPaged_ClampsPaging_AndTreatsDatesAsUtc()
    {
        AuditLogFilterDto? seen = null;
        _repo.Setup(r => r.GetPagedAsync(It.IsAny<AuditLogFilterDto>()))
            .Callback<AuditLogFilterDto>(f => seen = f)
            .ReturnsAsync(new PagedResultDto<AuditLog>([], 0, 1, 100));

        await Create().GetPagedAsync(new AuditLogFilterDto(
            From: new DateTime(2026, 12, 1), PageNumber: 0, PageSize: 5000));

        Assert.Equal(1, seen!.PageNumber);
        Assert.Equal(100, seen.PageSize);
        Assert.Equal(DateTimeKind.Utc, seen.From!.Value.Kind);
    }

    [Fact]
    public async Task GetPaged_FromAfterTo_Throws() =>
        await Assert.ThrowsAsync<ArgumentException>(() => Create().GetPagedAsync(
            new AuditLogFilterDto(From: new DateTime(2026, 12, 10), To: new DateTime(2026, 12, 1))));
}

public class AuditLogAuthorizationTests
{
    [Fact]
    public void Controller_IsAdminOnly()
    {
        var attribute = typeof(AuditLogsController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.Equal("Admin", attribute?.Roles);
        Assert.DoesNotContain(typeof(AuditLogsController).GetMethods(),
            m => m.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
    }

    [Theory]
    [InlineData("42", 42)]
    [InlineData("not-a-number", null)]
    public void CurrentUser_IsReadFromTheToken(string claim, int? expected)
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, claim)]))
        };
        var accessor = new CurrentUserAccessor(new HttpContextAccessor { HttpContext = context });

        Assert.Equal(expected, accessor.UserId);
    }
}

public sealed class AuditLogRepositoryTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private AppDbContext _db = null!;
    private AuditLogRepository _repo = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

        await _db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "Users" (
                "Id" INTEGER PRIMARY KEY, "RoleId" INTEGER NOT NULL,
                "FullName" TEXT NOT NULL, "Email" TEXT NOT NULL,
                "PhoneNumber" TEXT NOT NULL, "PasswordHash" TEXT NOT NULL,
                "LicenceNumber" TEXT NULL, "ImageURL" TEXT NULL, "JoinedAt" TEXT NULL,
                "CurrentScore" TEXT NULL, "RiskLevel" TEXT NOT NULL,
                "IsActive" INTEGER NOT NULL, "MustChangePassword" INTEGER NOT NULL,
                "Status" INTEGER NOT NULL);
            INSERT INTO "Users" VALUES
                (1, 1, 'Alice Admin', 'a@test', '1', 'x', NULL, NULL, NULL, NULL, 'NoData', 1, 0, 1),
                (2, 2, 'Mona Manager', 'm@test', '2', 'x', NULL, NULL, NULL, NULL, 'NoData', 1, 0, 1);
                            ALTER TABLE "Users"
            ADD COLUMN "TokenVersion" INTEGER NOT NULL DEFAULT 0;
            CREATE TABLE "AuditLogs" (
                "Id" INTEGER PRIMARY KEY AUTOINCREMENT, "UserId" INTEGER NULL,
                "Action" TEXT NOT NULL, "EntityType" TEXT NOT NULL,
                "EntityId" INTEGER NOT NULL, "Details" TEXT NOT NULL,
                "Timestamp" TEXT NOT NULL);
            """);

        _repo = new AuditLogRepository(_db);
        await Add(1, "UserRoleChanged", "User", 7, "Role changed from Driver to Admin.", 1);
        await Add(1, "ScoreRuleUpdated", "ScoreRule", 3, "points 5 -> 8", 2);
        await Add(2, "CoachingScheduled", "CoachingSession", 4, "Topic: Speeding", 3);
    }

    private Task Add(int user, string action, string type, int id, string details, int day) =>
        _repo.AddAsync(new AuditLog
        {
            UserId = user, Action = action, EntityType = type, EntityId = id, Details = details,
            Timestamp = new DateTime(2026, 12, day, 10, 0, 0, DateTimeKind.Utc)
        });

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task NoFilters_ReturnsNewestFirst_WithUser()
    {
        var page = await _repo.GetPagedAsync(new AuditLogFilterDto());

        Assert.Equal(3, page.TotalCount);
        Assert.Equal("CoachingScheduled", page.Items[0].Action);
        Assert.Equal("Mona Manager", page.Items[0].User?.FullName);
    }

    [Fact]
    public async Task Filters_ByUserActionEntityAndDate()
    {
        Assert.Equal(2, (await _repo.GetPagedAsync(new(UserId: 1))).TotalCount);
        Assert.Equal(1, (await _repo.GetPagedAsync(new(Action: "scoreruleupdated"))).TotalCount);
        Assert.Equal(1, (await _repo.GetPagedAsync(new(EntityType: "User", EntityId: 7))).TotalCount);
        Assert.Equal(1, (await _repo.GetPagedAsync(new(
            From: new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc),
            To: new DateTime(2026, 12, 2, 23, 0, 0, DateTimeKind.Utc)))).TotalCount);
    }

    [Theory]
    [InlineData("speeding", 1)]
    [InlineData("ROLE", 1)]
    [InlineData("alice", 2)]
    [InlineData("nothing-matches", 0)]
    public async Task Search_MatchesTextAndUserName(string term, int expected) =>
        Assert.Equal(expected, (await _repo.GetPagedAsync(new(Search: term))).TotalCount);

    [Fact]
    public async Task Pagination_ReturnsTheRequestedPage()
    {
        var page = await _repo.GetPagedAsync(new(PageNumber: 2, PageSize: 2));

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal("UserRoleChanged", Assert.Single(page.Items).Action);
    }

    [Fact]
    public async Task FailedInsert_DoesNotStayTracked()
    {
        await _db.Database.ExecuteSqlRawAsync("""DROP TABLE "AuditLogs";""");
        var log = new AuditLog { Action = "A", EntityType = "E", Details = "d" };

        await Assert.ThrowsAnyAsync<Exception>(() => _repo.AddAsync(log));

        Assert.Equal(EntityState.Detached, _db.Entry(log).State);
    }
}

public class AuditLogHookTests
{
    private readonly Mock<IAuditLogService> _audit = new();

    private void VerifyLogged(string action, string entity, int id, int? userId = null) =>
        _audit.Verify(a => a.LogAsync(action, entity, id, It.IsAny<string>(), userId), Times.Once);

    private UserService Users(Mock<IUserRepository> users, Mock<IRoleRepository> roles) => new(
        users.Object, roles.Object,
        null!, null!, null!,
        new ChangeUserRoleDtoValidator(), new ChangeUserStatusDtoValidator(),
        null!, auditLog: _audit.Object);

    [Fact]
    public async Task RoleChange_IsLogged_WithOldAndNewRole()
    {
        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetUserByIdAsync(7)).ReturnsAsync(new Core.Entities.User.User
        {
            Id = 7, RoleId = 3, Role = new() { Id = 3, Name = "Driver" }
        });
        users.Setup(r => r.ChangUserRole(7, 2)).ReturnsAsync(true);
        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.GetByNameAsync("SafetyManager"))
            .ReturnsAsync(new Core.Entities.User.Role { Id = 2, Name = "SafetyManager" });

        await Users(users, roles).ChangUserRole(7, "SafetyManager");

        _audit.Verify(a => a.LogAsync("UserRoleChanged", "User", 7,
            "Role changed from Driver to SafetyManager.", null), Times.Once);
    }

    [Fact]
    public async Task Deactivation_IsLogged_WithTheAdmin()
    {
        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetUserByIdAsync(7)).ReturnsAsync(new Core.Entities.User.User
        {
            Id = 7, Role = new() { Id = 3, Name = "Driver" }
        });
        users.Setup(r => r.ChangeUserStatus(7, false)).ReturnsAsync(true);

        await Users(users, new()).DeactivateUserAsync(7, currentUserId: 1);

        VerifyLogged("UserDeactivated", "User", 7, userId: 1);
    }

    [Fact]
    public async Task FailedDeactivation_IsNotLogged()
    {
        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetUserByIdAsync(7)).ReturnsAsync(new Core.Entities.User.User { Id = 7 });
        users.Setup(r => r.ChangeUserStatus(7, false)).ReturnsAsync(false);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Users(users, new()).DeactivateUserAsync(7, 1));

        _audit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ScoreRule_UpdateAndDelete_AreLogged()
    {
        var repo = new Mock<IScoreRuleRepository>();
        repo.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(new ScoreRule { Id = 3, PenaltyPoints = 5, IsActive = true });
        var service = new ScoreRuleService(repo.Object,
            new InlineValidator<Core.DTOs.ScoreRulesDTOs.CreateScoreRuleDto>(),
            new InlineValidator<Core.DTOs.ScoreRulesDTOs.UpdateScoreRuleDto>(),
            auditLog: _audit.Object);

        await service.UpdateAsync(3, new(8, false));
        await service.DeleteAsync(3);

        VerifyLogged("ScoreRuleUpdated", "ScoreRule", 3);
        VerifyLogged("ScoreRuleDeactivated", "ScoreRule", 3);
    }

    [Fact]
    public async Task ScoreRule_Create_IsLogged()
    {
        var repo = new Mock<IScoreRuleRepository>();
        repo.Setup(r => r.CreateAsync(It.IsAny<ScoreRule>()))
            .ReturnsAsync((ScoreRule rule) => { rule.Id = 12; return rule; });
        var service = new ScoreRuleService(repo.Object,
            new InlineValidator<Core.DTOs.ScoreRulesDTOs.CreateScoreRuleDto>(),
            new InlineValidator<Core.DTOs.ScoreRulesDTOs.UpdateScoreRuleDto>(),
            auditLog: _audit.Object);

        await service.CreateAsync(new(Core.Enums.EventType.Speeding, 5, true));

        VerifyLogged("ScoreRuleCreated", "ScoreRule", 12);
    }

    [Theory]
    [InlineData(true, "DisputeAccepted")]
    [InlineData(false, "DisputeDismissed")]
    public async Task DisputeDecision_IsLogged_WithTheManager(bool accept, string action)
    {
        var events = new Mock<IDrivingEventRepository>();
        events.Setup(r => r.GetWithTripAsync(77)).ReturnsAsync(new DrivingEvent
        {
            Id = 77, TripId = 20,
            ReviewStatus = Core.Enums.EventReviewStatus.Disputed,
            Trip = new Trip { Id = 20, DriverId = 10 }
        });
        var service = new DrivingEventService(events.Object,
            new Mock<ITripRepository>().Object, new Mock<IScoringService>().Object,
            new Mock<INotificationService>().Object, new Mock<IUserRepository>().Object,
            new Mock<IDrivingEventPublisher>().Object, NullLogger<DrivingEventService>.Instance,
            auditLog: _audit.Object);

        if (accept)
            await service.AcceptAsync(77, 5);
        else
            await service.DismissAsync(77, 5, new DismissEventDto("False positive"));

        VerifyLogged(action, "DrivingEvent", 77, userId: 5);
    }

    private CoachingService Coaching(CoachingSession session, Mock<ICoachingSessionRepository> repo)
    {
        repo.Setup(r => r.GetByIdAsync(session.Id)).ReturnsAsync(session);
        return new CoachingService(
     repo.Object,
     new Mock<INotificationService>().Object,
     new Mock<IUserRepository>().Object,
     _audit.Object
 );
    }

    [Fact]
    public async Task Coaching_Schedule_IsLogged_WithTheManager()
    {
        var repo = new Mock<ICoachingSessionRepository>();
        repo.Setup(r => r.GetDriverEventsAsync(10, It.IsAny<List<int>>()))
            .ReturnsAsync([new DrivingEvent { Id = 77 }]);
        repo.Setup(r => r.CreateAsync(It.IsAny<CoachingSession>()))
            .ReturnsAsync((CoachingSession s) => { s.Id = 4; return s; });
        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetUserByIdAsync(10)).ReturnsAsync(new Core.Entities.User.User
        {
            Id = 10, Role = new() { Name = "Driver" }
        });
        var service = new CoachingService(
      repo.Object,
      new Mock<INotificationService>().Object,
      users.Object,
      _audit.Object
  );

        await service.ScheduleAsync(5, new(10, DateTime.UtcNow.AddDays(1), "Speeding", [77]));

        VerifyLogged("CoachingScheduled", "CoachingSession", 4, userId: 5);
    }

    [Fact]
    public async Task Coaching_Reschedule_IsLogged()
    {
        var session = new CoachingSession { Id = 4, ScheduledAt = DateTime.UtcNow.AddDays(1) };

        await Coaching(session, new()).RescheduleAsync(4, new(DateTime.UtcNow.AddDays(2)));

        VerifyLogged("CoachingRescheduled", "CoachingSession", 4);
    }

    [Fact]
    public async Task Coaching_Complete_IsLogged()
    {
        var session = new CoachingSession { Id = 4, ScheduledAt = DateTime.UtcNow.AddDays(-1) };

        await Coaching(session, new()).CompleteAsync(4, new("Went well"));

        VerifyLogged("CoachingCompleted", "CoachingSession", 4);
    }

    [Fact]
    public async Task Coaching_Missed_IsLogged()
    {
        var session = new CoachingSession { Id = 4, ScheduledAt = DateTime.UtcNow.AddDays(-1) };

        await Coaching(session, new()).MarkMissedAsync(4);

        VerifyLogged("CoachingMissed", "CoachingSession", 4);
    }
}
