using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SafeDrive.API.Controllers;
using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;
using SafeDrive.Core.Validators;

namespace SafeDrive.Tests.Dashboard;

public class DashboardControllerAuthorizationTests
{
    private readonly Mock<IDashboardService> _dashboardService = new();

    private DashboardController CreateController(int? userId = 1, string? role = UserRoles.Admin)
    {
        var controller = new DashboardController(
            _dashboardService.Object,
            new FleetScoreHistoryFilterDtoValidator(),
            new EventsByTypeFilterDtoValidator(),
            new DriverWeeklyHistoryFilterDtoValidator());

        var claims = new List<Claim>();
        if (userId.HasValue)
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()));
        if (!string.IsNullOrEmpty(role))
            claims.Add(new Claim(ClaimTypes.Role, role));

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
            }
        };

        return controller;
    }

    [Fact]
    public void DashboardController_HasAuthorizeAttributeAndDashboardRoute()
    {
        var controllerType = typeof(DashboardController);

        var authorize = controllerType.GetCustomAttribute<AuthorizeAttribute>();
        var route = controllerType.GetCustomAttribute<RouteAttribute>();

        Assert.NotNull(authorize);
        Assert.NotNull(route);
        Assert.Equal("api/dashboard", route!.Template);
    }

    [Theory]
    [InlineData(nameof(DashboardController.GetFleetScoreHistory), "fleet-score-history", new[] { UserRoles.Admin, UserRoles.SafetyManger }, new[] { UserRoles.Driver })]
    [InlineData(nameof(DashboardController.GetEventsByType), "events-by-type", new[] { UserRoles.Admin, UserRoles.SafetyManger }, new[] { UserRoles.Driver })]
    [InlineData(nameof(DashboardController.GetDriverWeeklyScoreHistory), "drivers/{driverId:int}/weekly-score-history", new[] { UserRoles.Admin, UserRoles.SafetyManger, UserRoles.Driver }, new string[0])]
    public void ChartEndpoints_EnforceExpectedRoutesAndRoleAuthorization(
        string methodName,
        string expectedRoute,
        string[] allowedRoles,
        string[] forbiddenRoles)
    {
        var method = typeof(DashboardController).GetMethod(methodName);
        Assert.NotNull(method);

        var httpGet = method!.GetCustomAttribute<HttpGetAttribute>();
        var authorize = method.GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(httpGet);
        Assert.Equal(expectedRoute, httpGet!.Template);
        Assert.NotNull(authorize);
        Assert.NotNull(authorize!.Roles);

        var configuredRoles = authorize.Roles!
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        foreach (var role in allowedRoles)
            Assert.Contains(role, configuredRoles);

        foreach (var role in forbiddenRoles)
            Assert.DoesNotContain(role, configuredRoles);
    }

    [Fact]
    public async Task GetFleetScoreHistory_ValidRequest_ReturnsOkWithChartData()
    {
        var expected = new List<FleetScoreHistoryDto>
        {
            new(new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), 84.5m)
        };

        _dashboardService
            .Setup(s => s.GetFleetScoreHistoryAsync(It.Is<FleetScoreHistoryFilterDto>(f => f.Weeks == 8)))
            .ReturnsAsync(expected);

        var controller = CreateController(userId: 1, role: UserRoles.Admin);
        var response = await controller.GetFleetScoreHistory();

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(expected, ok.Value);
    }

    [Fact]
    public async Task GetFleetScoreHistory_InvalidWeeks_ReturnsValidationProblem()
    {
        var controller = CreateController(userId: 1, role: UserRoles.SafetyManger);
        var response = await controller.GetFleetScoreHistory(new FleetScoreHistoryFilterDto(Weeks: 0));

        var badRequest = Assert.IsType<BadRequestObjectResult>(response.Result);
        Assert.IsType<ValidationProblemDetails>(badRequest.Value);
        _dashboardService.Verify(
            s => s.GetFleetScoreHistoryAsync(It.IsAny<FleetScoreHistoryFilterDto>()),
            Times.Never);
    }

    [Fact]
    public async Task GetEventsByType_ValidRequest_ReturnsOkWithChartData()
    {
        var expected = new List<EventsByTypeDto>
        {
            new(EventType.Speeding, 5),
            new(EventType.HarshBraking, 2)
        };

        _dashboardService
            .Setup(s => s.GetEventsByTypeAsync(It.Is<EventsByTypeFilterDto>(f => f.Days == 30 && !f.IncludeDismissed)))
            .ReturnsAsync(expected);

        var controller = CreateController(userId: 2, role: UserRoles.SafetyManger);
        var response = await controller.GetEventsByType();

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(expected, ok.Value);
    }

    [Fact]
    public async Task GetEventsByType_InvalidFilter_ReturnsValidationProblem()
    {
        var controller = CreateController(userId: 1, role: UserRoles.Admin);
        var response = await controller.GetEventsByType(new EventsByTypeFilterDto(Days: 500));

        var badRequest = Assert.IsType<BadRequestObjectResult>(response.Result);
        Assert.IsType<ValidationProblemDetails>(badRequest.Value);
    }

    [Fact]
    public async Task GetDriverWeeklyScoreHistory_DriverAccessingOwnHistory_ReturnsOk()
    {
        var expected = new List<DriverScoreHistoryDto>
        {
            new(new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), 88m, RiskLevel.Low)
        };

        _dashboardService
            .Setup(s => s.GetDriverWeeklyScoreHistoryAsync(
                7,
                7,
                UserRoles.Driver,
                It.Is<DriverWeeklyHistoryFilterDto>(f => f.Weeks == 8)))
            .ReturnsAsync(expected);

        var controller = CreateController(userId: 7, role: UserRoles.Driver);
        var response = await controller.GetDriverWeeklyScoreHistory(7);

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(expected, ok.Value);
    }

    [Fact]
    public async Task GetDriverWeeklyScoreHistory_DriverAccessingAnotherDriver_ThrowsForbidden()
    {
        _dashboardService
            .Setup(s => s.GetDriverWeeklyScoreHistoryAsync(
                7,
                99,
                UserRoles.Driver,
                It.IsAny<DriverWeeklyHistoryFilterDto>()))
            .ThrowsAsync(new ForbiddenException("You can only view your own weekly score history."));

        var controller = CreateController(userId: 99, role: UserRoles.Driver);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            controller.GetDriverWeeklyScoreHistory(7));
    }

    [Fact]
    public async Task GetDriverWeeklyScoreHistory_MissingUserIdClaim_ThrowsUnauthorizedAccess()
    {
        var controller = CreateController(userId: null, role: UserRoles.Driver);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            controller.GetDriverWeeklyScoreHistory(7));
    }

    [Fact]
    public async Task GetDriverWeeklyScoreHistory_NonPositiveDriverId_ThrowsArgumentOutOfRange()
    {
        var controller = CreateController(userId: 1, role: UserRoles.Admin);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            controller.GetDriverWeeklyScoreHistory(0));
    }
}
