using System.Net;
using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Infrastructure;
using FinishLine.Web.Models;
using FinishLine.Web.Models.Api;
using FinishLine.Web.Services;

namespace FinishLine.Web.Controllers;

/// <summary>
/// Base controller: the logged-in user from the session, central handling of failed API calls
/// and the TempData alert messages shown by the layout.
/// </summary>
public abstract class FinishLineControllerBase : Controller
{
    protected int? CurrentUserId => HttpContext.Session.GetUserId();
    protected UserRole? CurrentRole => HttpContext.Session.GetRole();

    // ---------- Alert messages (shown by the layout after a redirect) ----------

    protected void FlashSuccess(string message) => TempData[TempDataKeys.Success] = message;
    protected void FlashError(string message) => TempData[TempDataKeys.Error] = message;
    protected void FlashInfo(string message) => TempData[TempDataKeys.Info] = message;
    protected void FlashWarning(string message) => TempData[TempDataKeys.Warning] = message;

    /// <summary>Sends the user to their starting page: Organisers to the dashboard, Participants to Home.</summary>
    protected IActionResult RedirectToRoleHome(UserRole? role) => role == UserRole.Organiser
        ? RedirectToAction("Dashboard", "Organiser")
        : RedirectToAction("Index", "Home");

    /// <summary>
    /// Copies a 400/409 API response into ModelState so the form shows the messages next to the
    /// fields (when the API names a field the view model has) or in the validation summary.
    /// </summary>
    /// <param name="result">The failed API call.</param>
    /// <param name="model">The form's view model, used to match API field names to form fields.</param>
    /// <param name="prefix">Field name prefix when the form is a property of the page model, e.g. "Form".</param>
    protected void AddApiErrors(ApiResult result, object? model = null, string? prefix = null)
    {
        bool anyFieldError = false;
        foreach (var (field, messages) in result.ValidationErrors)
        {
            var known = !string.IsNullOrEmpty(field) && model?.GetType().GetProperty(field) != null;
            var key = known ? (prefix == null ? field : $"{prefix}.{field}") : string.Empty;
            foreach (var message in messages.DefaultIfEmpty("This value is not valid."))
            {
                ModelState.AddModelError(key, message);
                anyFieldError |= known;
            }
        }

        // Field errors already show next to the inputs; everything else goes in the summary
        if (!anyFieldError)
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Please check your details and try again.");
    }

    /// <summary>
    /// Turns a failed API call into the right response:
    /// 401 (session expired) -> clear the session and go to Login, 403 -> Access denied, 404 -> Not found page,
    /// 400/409 -> error alert and back to <paramref name="fallback"/>, anything else -> friendly error page.
    /// </summary>
    protected IActionResult ApiFailure(ApiResult result, IActionResult? fallback = null)
    {
        switch (result.StatusCode)
        {
            case HttpStatusCode.Unauthorized:
                HttpContext.Session.SignOut();
                FlashInfo("Your session has expired. Please log in again.");
                return RedirectToAction("Login", "Account", new { returnUrl = CurrentLocalUrl() });

            case HttpStatusCode.Forbidden:
                return RedirectToAction("AccessDenied", "Error");

            case HttpStatusCode.NotFound:
                return NotFound(); // re-executed as the friendly 404 page

            case HttpStatusCode.BadRequest:
            case HttpStatusCode.Conflict:
                FlashError(result.ErrorMessage ?? "That could not be saved.");
                return fallback ?? RedirectToAction("Index", "Home");

            default:
                Response.StatusCode = (int)result.StatusCode;
                return View("Error", new ErrorViewModel
                {
                    StatusCode = (int)result.StatusCode,
                    Title = result.StatusCode == HttpStatusCode.ServiceUnavailable ? "Service unavailable" : "Something went wrong",
                    Message = result.ErrorMessage ?? "Please try again in a moment.",
                    RequestId = HttpContext.TraceIdentifier
                });
        }
    }

    private string? CurrentLocalUrl() =>
        HttpMethods.IsGet(Request.Method) ? Request.PathBase + Request.Path + Request.QueryString : null;
}
