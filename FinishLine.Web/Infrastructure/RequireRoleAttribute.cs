using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using FinishLine.Web.Models.Api;

namespace FinishLine.Web.Infrastructure;

/// <summary>
/// Protects an MVC action or controller using the MVC session.
/// Not logged in -> Login page (with a returnUrl and a friendly message).
/// Logged in with the wrong role -> Access denied page.
/// Usage: [RequireRole] (any logged-in user) or [RequireRole(UserRole.Organiser)].
/// The API still checks every call itself - this only stops users reaching pages they cannot use.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequireRoleAttribute : Attribute, IAuthorizationFilter
{
    private readonly UserRole[] _roles;

    public RequireRoleAttribute(params UserRole[] roles)
    {
        _roles = roles;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        var session = http.Session;

        if (!session.IsLoggedIn())
        {
            var tempData = http.RequestServices.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(http);
            tempData[TempDataKeys.Info] = "Please log in to continue.";

            // Only return to GET pages - a form POST cannot be replayed after logging in
            var returnUrl = HttpMethods.IsGet(http.Request.Method)
                ? http.Request.PathBase + http.Request.Path + http.Request.QueryString
                : null;
            context.Result = new RedirectToActionResult("Login", "Account", new { returnUrl });
            return;
        }

        if (_roles.Length > 0 && !_roles.Contains(session.GetRole()!.Value))
            context.Result = new RedirectToActionResult("AccessDenied", "Error", null);
    }
}
