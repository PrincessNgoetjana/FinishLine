using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using FinishLine.API.Models;

namespace FinishLine.API.Auth;

/// <summary>
/// Protects an endpoint using the session.
/// Not logged in -> 401 Unauthorized. Logged in with the wrong role -> 403 Forbidden.
/// Usage: [SessionAuthorize] (any logged-in user) or [SessionAuthorize(UserRole.Organiser)].
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class SessionAuthorizeAttribute : Attribute, IAuthorizationFilter
{
    private readonly UserRole[] _roles;

    public SessionAuthorizeAttribute(params UserRole[] roles)
    {
        _roles = roles;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var session = context.HttpContext.Session;
        var userId = session.GetInt32(SessionKeys.UserId);
        var role = session.GetString(SessionKeys.Role);

        if (userId is null || string.IsNullOrEmpty(role))
        {
            context.Result = new UnauthorizedObjectResult(new { message = "You must be logged in to access this resource." });
            return;
        }

        if (_roles.Length > 0 && !_roles.Any(r => r.ToString() == role))
        {
            context.Result = new ObjectResult(new { message = $"Access denied. This action is only available to: {string.Join(", ", _roles)}." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
