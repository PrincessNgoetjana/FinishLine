using System.Net;
using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Infrastructure;
using FinishLine.Web.Models;
using FinishLine.Web.Models.Api;
using FinishLine.Web.Services;

namespace FinishLine.Web.Controllers;

/// <summary>Public event pages and enrolling. The API checks the enrolment rules (full, already enrolled).</summary>
public class EventsController : FinishLineControllerBase
{
    private readonly FinishLineApiClient _api;

    public EventsController(FinishLineApiClient api)
    {
        _api = api;
    }

    /// <summary>/Events shows the same upcoming events list as the home page (filters are kept).</summary>
    [HttpGet]
    public IActionResult Index() => Redirect(Url.Action("Index", "Home") + Request.QueryString);

    /// <summary>
    /// Event details with its categories (GET /api/events/{id} and /categories). A logged-in
    /// participant also sees their enrolment in this event, or the enrol form.
    /// </summary>
    /// <param name="id">The event ID.</param>
    /// <param name="ct">Cancelled if the user leaves the page.</param>
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var ev = await _api.GetEventAsync(id, ct);
        if (!ev.Success) return ApiFailure(ev);

        var categories = await _api.GetCategoriesAsync(id, ct);
        if (!categories.Success) return ApiFailure(categories);

        var model = new EventDetailsViewModel
        {
            Event = ev.Data!,
            Categories = categories.Data!.OrderBy(c => c.DistanceKm).ThenBy(c => c.Name).ToList()
        };

        if (CurrentRole == UserRole.Participant)
        {
            var mine = await _api.GetMyEnrolmentsAsync(ct);
            if (mine.StatusCode == HttpStatusCode.Unauthorized) return ApiFailure(mine);

            // Prefer the active enrolment; otherwise show a cancelled one so the participant knows
            model.MyEnrolment = mine.Data?
                .Where(e => e.EventId == id)
                .OrderBy(e => e.Status == EnrolmentStatus.Registered ? 0 : 1)
                .FirstOrDefault();
        }

        return View(model);
    }

    /// <summary>
    /// Enrols the logged-in participant in the chosen category
    /// (POST /api/events/{eventId}/categories/{categoryId}/enrolments). Saved immediately.
    /// </summary>
    /// <param name="id">The event ID.</param>
    /// <param name="selectedCategoryId">The category chosen in the dropdown.</param>
    /// <param name="ct">Cancelled if the user leaves the page.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole(UserRole.Participant)]
    public async Task<IActionResult> Enrol(int id, int? selectedCategoryId, CancellationToken ct)
    {
        var backToDetails = RedirectToAction(nameof(Details), new { id });

        if (selectedCategoryId is null)
        {
            FlashError("Please choose a category to enrol in.");
            return backToDetails;
        }

        // "Category full" and "already enrolled" come back from the API as 409 with a message
        var result = await _api.EnrolAsync(id, selectedCategoryId.Value, ct);
        if (result.StatusCode == HttpStatusCode.NotFound)
        {
            // The category was deleted while the page was open - stay on the event page
            FlashError(result.ErrorMessage ?? "That category is no longer available.");
            return backToDetails;
        }
        if (!result.Success) return ApiFailure(result, backToDetails);

        FlashSuccess($"You're enrolled in {result.Data!.EventName} ({result.Data.CategoryName}). See you at the start line!");
        return RedirectToAction("Enrolments", "Participant");
    }
}
