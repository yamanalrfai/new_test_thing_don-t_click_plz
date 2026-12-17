using System.Security.Claims;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Middleware;

// Only HTTP identity extraction and request dispatch belong to middleware.
// AuthService owns the business rule, using current DB state rather than a stale JWT claim.
public sealed class MustChangePasswordMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAuthService authService)
    {
        var isLoginRequest = context.Request.Path.Equals(
            "/api/auth/login", StringComparison.OrdinalIgnoreCase)
            && HttpMethods.IsPost(context.Request.Method);
        var isRecovery = context.GetEndpoint()?.Metadata
            .GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>()?.ControllerTypeInfo
            .AsType() == typeof(SafeDrive.API.Controllers.PasswordRecoveryController);
        if (!isLoginRequest && !isRecovery && context.User.Identity?.IsAuthenticated == true)
        {
            var userClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? context.User.FindFirst("sub")?.Value
                ?? context.User.FindFirst("id")?.Value;

            if (!int.TryParse(userClaim, out var userId) || userId <= 0)
                throw new UnauthorizedAccessException("Invalid authenticated user ID.");

            var isPasswordChangeRequest =
                context.Request.Path.Equals("/api/auth/changepassword", StringComparison.OrdinalIgnoreCase)
                && HttpMethods.IsPost(context.Request.Method);

            await authService.EnsureAuthenticatedAccessAsync(userId, isPasswordChangeRequest);
        }

        await next(context);
    }
}
