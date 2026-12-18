using Microsoft.AspNetCore.SignalR;
using SafeDrive.API.Hubs;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Services;

public sealed class SignalRDrivingEventPublisher(
    IHubContext<SafetyHub> hubContext) : IDrivingEventPublisher
{
    public Task PublishNewEventAsync(
        DrivingEventResponseDto drivingEvent)
    {
        return hubContext.Clients
            .Group(SafetyHub.SafetyGroup)
            .SendCoreAsync(
                "DrivingEventReceived",
                new object[] { drivingEvent });
    }
}