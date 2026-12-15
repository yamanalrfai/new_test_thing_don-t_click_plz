using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SafeDrive.API.Controllers;
using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;
using SafeDrive.Core.Validators;

namespace SafeDrive.Tests.Scorecards;

// FR-27: GET api/dashboard/driver
public class DriverScorecardControllerTests
{
    private readonly Mock<IDashboardService> _dashboardService = new();

    private DashboardController CreateController(int? userId, string? role = UserRoles.Driver)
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
    public void GetDriverDashboard_IsAGetOnDriverRouteForDriversOnly()
    {
        var method = typeof(DashboardController).GetMethod(nameof(DashboardController.GetDriverDashboard));
        Assert.NotNull(method);

        var httpGet = method!.GetCustomAttribute<HttpGetAttribute>();
        var authorize = method.GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(httpGet);
        Assert.Equal("driver", httpGet!.Template);
        Assert.NotNull(authorize);
        Assert.Equal(UserRoles.Driver, authorize!.Roles);
    }

    [Fact]
    public async Task GetDriverDashboard_UsesTheDriverIdFromTheToken()
    {
        var expected = new DriverScorecardDto(
            7, "Sara Haddad", 82.5m, RiskLevel.Low, [], []);
        _dashboardService.Setup(s => s.GetDriverScorecardAsync(7)).ReturnsAsync(expected);

        var response = await CreateController(userId: 7).GetDriverDashboard();

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Same(expected, ok.Value);
        // No other driver id can be requested: the method takes no parameters.
        _dashboardService.Verify(s => s.GetDriverScorecardAsync(It.IsAny<int>()), Times.Once);
    }

    [Fact]
    public async Task GetDriverDashboard_MissingUserIdClaim_ThrowsUnauthorizedAccess()
    {
        var controller = CreateController(userId: null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => controller.GetDriverDashboard());

        _dashboardService.Verify(s => s.GetDriverScorecardAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetDriverDashboard_WhenServiceReportsNotFound_PropagatesTheException()
    {
        _dashboardService
            .Setup(s => s.GetDriverScorecardAsync(7))
            .ThrowsAsync(new NotFoundException("Driver 7 was not found."));

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateController(userId: 7).GetDriverDashboard());
    }
}
