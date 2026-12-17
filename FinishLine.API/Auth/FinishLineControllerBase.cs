using Microsoft.AspNetCore.Mvc;
using FinishLine.API.Models;

namespace FinishLine.API.Auth;

/// <summary>Base controller giving access to the logged-in user stored in the session.</summary>
public abstract class FinishLineControllerBase : ControllerBase
{
    /// <summary>ID of the logged-in user (OrganiserID or ParticipantID).</summary>
    protected int CurrentUserId => HttpContext.Session.GetInt32(SessionKeys.UserId) ?? 0;

    /// <summary>Role of the logged-in user.</summary>
    protected UserRole? CurrentRole =>
        Enum.TryParse<UserRole>(HttpContext.Session.GetString(SessionKeys.Role), out var role) ? role : null;

    /// <summary>Returns 403 Forbidden with a message (e.g. editing another organiser's event).</summary>
    protected ObjectResult Forbidden(string message) =>
        StatusCode(StatusCodes.Status403Forbidden, new { message });
}
