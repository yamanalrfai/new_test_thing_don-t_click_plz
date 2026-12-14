using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SafeDrive.API.Controllers;
using SafeDrive.Core.DTOs.Reports;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;
using SafeDrive.Core.Validators;

namespace SafeDrive.Tests.Reports;

public class ReportsControllerAuthorizationAndValidationTests
{
    private readonly Mock<IReportService> _reportService = new();

    private ReportsController CreateController(int? userId = 1, string role = UserRoles.Admin)
    {
        var controller = new ReportsController(
            _reportService.Object,
            new DriverScorecardFilterDtoValidator());

        var claims = new List<Claim>();
        if (userId.HasValue)
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()));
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
    public void ReportsController_HasAuthorizationAndRoute()
    {
        var type = typeof(ReportsController);

        var authorize = type.GetCustomAttribute<AuthorizeAttribute>();
        var route = type.GetCustomAttribute<RouteAttribute>();

        Assert.NotNull(authorize);
        Assert.NotNull(route);
        Assert.Equal("api/reports", route!.Template);

        var roles = authorize!.Roles!
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains(UserRoles.Admin, roles);
        Assert.Contains(UserRoles.SafetyManger, roles);
        Assert.Contains(UserRoles.Driver, roles);
    }

    [Theory]
    [InlineData(nameof(ReportsController.GetScorecard), "drivers/{driverId:int}/scorecard")]
    [InlineData(nameof(ReportsController.ExportPdf), "drivers/{driverId:int}/scorecard/pdf")]
    [InlineData(nameof(ReportsController.ExportExcel), "drivers/{driverId:int}/scorecard/excel")]
    public void ReportEndpoints_HaveExpectedRoutes(string methodName, string expectedRoute)
    {
        var method = typeof(ReportsController).GetMethod(methodName);
        Assert.NotNull(method);

        var httpGet = method!.GetCustomAttribute<HttpGetAttribute>();
        Assert.NotNull(httpGet);
        Assert.Equal(expectedRoute, httpGet!.Template);
    }

    [Fact]
    public async Task GetScorecard_InvalidRange_ReturnsValidationProblemWithoutCallingService()
    {
        var controller = CreateController();

        var result = await controller.GetScorecard(
            5,
            new DateTime(2026, 12, 10),
            new DateTime(2026, 12, 1));

        Assert.IsType<BadRequestObjectResult>(result);
        _reportService.Verify(s => s.GetDriverScorecardAsync(
            It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task GetScorecard_DriverAccessingAnotherDriver_ThrowsForbidden()
    {
        var controller = CreateController(userId: 7, role: UserRoles.Driver);

        await Assert.ThrowsAsync<ForbiddenException>(() => controller.GetScorecard(
            8,
            new DateTime(2026, 12, 1),
            new DateTime(2026, 12, 10)));

        _reportService.Verify(s => s.GetDriverScorecardAsync(
            It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task GetScorecard_DriverAccessingOwnScorecard_ReturnsOk()
    {
        var expected = new DriverScorecardReportDto(
            7,
            "Test Driver",
            new DateTime(2026, 12, 1),
            new DateTime(2026, 12, 10),
            88m,
            "Low",
            0m,
            new List<ReportTripDto>(),
            new List<ReportEventSummaryDto>(),
            new List<ReportCoachingSessionDto>());

        _reportService
            .Setup(s => s.GetDriverScorecardAsync(7,
                It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(expected);

        var controller = CreateController(userId: 7, role: UserRoles.Driver);
        var result = await controller.GetScorecard(
            7,
            new DateTime(2026, 12, 1),
            new DateTime(2026, 12, 10));

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(expected, ok.Value);
    }
}
