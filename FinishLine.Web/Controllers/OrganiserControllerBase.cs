using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Infrastructure;
using FinishLine.Web.Models.Api;
using FinishLine.Web.Services;

namespace FinishLine.Web.Controllers;

/// <summary>
/// Shared code for the organiser pages. Every action needs a logged-in Organiser.
/// </summary>
[RequireRole(UserRole.Organiser)]
public abstract class OrganiserControllerBase : FinishLineControllerBase
{
    protected readonly FinishLineApiClient Api;

    protected OrganiserControllerBase(FinishLineApiClient api)
    {
        Api = api;
    }

    /// <summary>
    /// Loads an event (GET /api/events/{id}) for a management page. Event details are public in the API,
    /// so another organiser's event is turned away here with Access denied instead of showing a form whose
    /// save would fail. The API still checks ownership on every change.
    /// </summary>
    /// <returns>The event, or the response to send instead (404 page, Access denied, error page).</returns>
    protected async Task<(EventResponse? Event, IActionResult? Failure)> LoadOwnEventAsync(int eventId, CancellationToken ct)
    {
        var result = await Api.GetEventAsync(eventId, ct);
        if (!result.Success) return (null, ApiFailure(result));

        if (result.Data!.OrganiserId != CurrentUserId)
            return (null, RedirectToAction("AccessDenied", "Error"));

        return (result.Data, null);
    }
}
