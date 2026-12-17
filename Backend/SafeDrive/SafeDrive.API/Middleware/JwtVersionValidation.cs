using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Security;

namespace SafeDrive.API.Middleware;

public static class JwtVersionValidation
{
    public static async Task ValidateAsync(
        TokenValidatedContext context)
    {
        var id = context.Principal?
            .FindFirstValue(ClaimTypes.NameIdentifier);

        var version = context.Principal?
            .FindFirstValue(JwtTokenService.VersionClaim);

        if (!int.TryParse(id, out var userId) ||
            userId <= 0 ||
            !int.TryParse(version, out var tokenVersion))
        {
            context.Fail("Invalid session.");
            return;
        }

        var users = context.HttpContext.RequestServices
            .GetRequiredService<IUserRepository>();

        var user = await users.GetUserByIdAsync(userId);

        if (user is null ||
            !user.IsActive ||
            user.Status != UserStatus.Active ||
            user.TokenVersion != tokenVersion)
        {
            context.Fail("Session has expired or been revoked.");
        }
    }
}