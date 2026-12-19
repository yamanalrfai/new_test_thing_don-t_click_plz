using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SafeDrive.API.Controllers;
using SafeDrive.Core.DTOs.Badges;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;

namespace SafeDrive.Tests.Badges;

public class BadgesControllerTests
{
    private readonly Mock<IBadgeService> _badgeService = new();

    private BadgesController CreateController(int? userId = 1, string? role = UserRoles.Admin, string idClaimType = ClaimTypes.NameIdentifier)
    {
        var controller = new BadgesController(_badgeService.Object);
        var claims = new List<Claim>();

        if (userId.HasValue)
            claims.Add(new Claim(idClaimType, userId.Value.ToString()));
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
    public void BadgesController_HasAuthorizeAttributeRouteAndNoAnonymousEndpoints()
    {
        var type = typeof(BadgesController);

        var authorize = type.GetCustomAttribute<AuthorizeAttribute>();
        var route = type.GetCustomAttribute<RouteAttribute>();

        Assert.NotNull(authorize);
        Assert.NotNull(route);
        Assert.Equal("api/badges", route!.Template);
        Assert.DoesNotContain(type.GetMethods(),
            m => m.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
    }

    [Theory]
    [InlineData(nameof(BadgesController.GetAllBadges), null, new[] { UserRoles.Admin, UserRoles.SafetyManger, UserRoles.Driver }, new string[0])]
    [InlineData(nameof(BadgesController.GetMyBadges), "my-badges", new[] { UserRoles.Driver }, new[] { UserRoles.Admin, UserRoles.SafetyManger })]
    [InlineData(nameof(BadgesController.GetDriverBadges), "drivers/{driverId:int}", new[] { UserRoles.Admin, UserRoles.SafetyManger, UserRoles.Driver }, new string[0])]
    public void Endpoints_EnforceExpectedRoutesAndRoleAttributes(
        string methodName,
        string? expectedTemplate,
        string[] allowedRoles,
        string[] forbiddenRoles)
    {
        var method = typeof(BadgesController).GetMethod(methodName);
        Assert.NotNull(method);

        var httpGet = method!.GetCustomAttribute<HttpGetAttribute>();
        var authorize = method.GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(httpGet);
        Assert.Equal(expectedTemplate, httpGet!.Template);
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
    public async Task GetAllBadges_ReturnsOkWithBadgeCatalog()
    {
        IReadOnlyList<BadgeResponseDto> expected =
        [
            new BadgeResponseDto(1, BadgeNames.SmoothDriver, "Desc 1", "shield-check"),
            new BadgeResponseDto(2, BadgeNames.CleanMonth, "Desc 2", "award"),
            new BadgeResponseDto(3, BadgeNames.MostImproved, "Desc 3", "trending-up")
        ];
        _badgeService.Setup(s => s.GetAllBadgesAsync()).ReturnsAsync(expected);

        var controller = CreateController(userId: 5, role: UserRoles.Driver);
        var response = await controller.GetAllBadges();

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Same(expected, ok.Value);
    }

    [Theory]
    [InlineData(ClaimTypes.NameIdentifier)]
    [InlineData("sub")]
    public async Task GetMyBadges_ReadsDriverIdFromJwtClaimsAndReturnsOk(string claimType)
    {
        IReadOnlyList<DriverBadgeResponseDto> expected =
        [
            new DriverBadgeResponseDto(
                10, 17, "Driver 17", 1, BadgeNames.SmoothDriver, "Desc", "shield-check", "2026-W51", DateTime.UtcNow)
        ];
        _badgeService.Setup(s => s.GetMyBadgesAsync(17)).ReturnsAsync(expected);

        var controller = CreateController(userId: 17, role: UserRoles.Driver, idClaimType: claimType);
        var response = await controller.GetMyBadges();

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Same(expected, ok.Value);
        _badgeService.Verify(s => s.GetMyBadgesAsync(17), Times.Once);
    }

    [Fact]
    public async Task GetMyBadges_WithoutValidUserIdClaim_ThrowsUnauthorizedAccessException()
    {
        var controller = CreateController(userId: null, role: UserRoles.Driver);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => controller.GetMyBadges());
        _badgeService.Verify(s => s.GetMyBadgesAsync(It.IsAny<int>()), Times.Never);
    }

    [Theory]
    [InlineData(1, UserRoles.Admin, 7)]
    [InlineData(2, UserRoles.SafetyManger, 7)]
    [InlineData(7, UserRoles.Driver, 7)]
    public async Task GetDriverBadges_AuthorizedRolesAndSelfDriver_ReturnsOk(
        int requesterId,
        string requesterRole,
        int targetDriverId)
    {
        IReadOnlyList<DriverBadgeResponseDto> expected =
        [
            new DriverBadgeResponseDto(
                22, targetDriverId, "Driver 7", 2, BadgeNames.CleanMonth, "Desc", "award", "2026-12", DateTime.UtcNow)
        ];
        _badgeService
            .Setup(s => s.GetDriverBadgesAsync(targetDriverId, requesterId, requesterRole))
            .ReturnsAsync(expected);

        var controller = CreateController(userId: requesterId, role: requesterRole);
        var response = await controller.GetDriverBadges(targetDriverId);

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Same(expected, ok.Value);
    }

    [Fact]
    public async Task GetDriverBadges_DriverRequestingAnotherDriver_ThrowsForbiddenWithoutCallingService()
    {
        var controller = CreateController(userId: 7, role: UserRoles.Driver);

        await Assert.ThrowsAsync<ForbiddenException>(() => controller.GetDriverBadges(8));
        _badgeService.Verify(
            s => s.GetDriverBadgesAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task GetDriverBadges_NonPositiveDriverId_ThrowsArgumentOutOfRangeException()
    {
        var controller = CreateController(userId: 1, role: UserRoles.Admin);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => controller.GetDriverBadges(0));
    }
}
