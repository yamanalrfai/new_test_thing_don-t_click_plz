using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SafeDrive.API.Hubs;

[Authorize(Roles = "Admin,SafetyManager")]
public sealed class SafetyHub : Hub
{
    public const string SafetyGroup = "safety-managers";

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            SafetyGroup);

        await base.OnConnectedAsync();
    }
}