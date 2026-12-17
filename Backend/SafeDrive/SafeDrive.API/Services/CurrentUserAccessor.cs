using System.Security.Claims;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Services;

public class CurrentUserAccessor(IHttpContextAccessor httpContextAccessor) : ICurrentUserAccessor
{
    public int? UserId
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            var claim = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? user?.FindFirst("sub")?.Value
                ?? user?.FindFirst("id")?.Value;

            return int.TryParse(claim, out var id) ? id : null;
        }
    }
}
