using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SafeDrive.API.Controllers;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Service;

namespace SafeDrive.Tests.AuditLogs;

public class DisputeDecisionEndpointTests
{
    private readonly Mock<IDrivingEventService> _events = new();

    private DrivingEventsController Create(int userId) =>
        new(_events.Object, new Mock<IDrivingEventDisputeService>().Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, userId.ToString())]))
                }
            }
        };

    [Theory]
    [InlineData(nameof(DrivingEventsController.Accept))]
    [InlineData(nameof(DrivingEventsController.Dismiss))]
    public void Endpoints_AreForAdminAndSafetyManagerOnly(string method)
    {
        var attribute = typeof(DrivingEventsController).GetMethod(method)!
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.Equal("Admin,SafetyManager", attribute?.Roles);
    }

    [Fact]
    public async Task Accept_PassesEventIdAndUserIdFromToken()
    {
        var response = await Create(userId: 5).Accept(77);

        Assert.IsType<OkObjectResult>(response.Result);
        _events.Verify(s => s.AcceptAsync(77, 5), Times.Once);
    }

    [Fact]
    public async Task Dismiss_PassesEventIdUserIdFromTokenAndNote()
    {
        var dto = new DismissEventDto("False positive");

        var response = await Create(userId: 5).Dismiss(77, dto);

        Assert.IsType<OkObjectResult>(response.Result);
        _events.Verify(s => s.DismissAsync(77, 5, dto), Times.Once);
    }
}
