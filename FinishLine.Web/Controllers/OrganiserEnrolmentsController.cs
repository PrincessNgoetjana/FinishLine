using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Models;
using FinishLine.Web.Models.Api;
using FinishLine.Web.Services;

namespace FinishLine.Web.Controllers;

/// <summary>Everyone enrolled in one of the organiser's events (GET /api/events/{eventId}/enrolments).</summary>
[Route("Organiser/Events/{eventId:int}/Enrolments")]
public class OrganiserEnrolmentsController : OrganiserControllerBase
{
    public OrganiserEnrolmentsController(FinishLineApiClient api) : base(api)
    {
    }

    /// <summary>The event's enrolments, optionally filtered by category and status (kept in the query string).</summary>
    /// <param name="eventId">The event ID.</param>
    /// <param name="categoryId">Only show this category.</param>
    /// <param name="status">Only show Registered or Cancelled enrolments.</param>
    /// <param name="ct">Cancelled if the user leaves the page.</param>
    [HttpGet("")]
    public async Task<IActionResult> Index(int eventId, int? categoryId, EnrolmentStatus? status, CancellationToken ct)
    {
        var (ev, failure) = await LoadOwnEventAsync(eventId, ct);
        if (failure != null) return failure;

        var enrolments = await Api.GetEventEnrolmentsAsync(eventId, ct);
        if (!enrolments.Success) return ApiFailure(enrolments);

        var categories = await Api.GetCategoriesAsync(eventId, ct);
        if (!categories.Success) return ApiFailure(categories);

        return View(new EventEnrolmentsViewModel
        {
            Event = ev!,
            Categories = categories.Data!.OrderBy(c => c.DistanceKm).ThenBy(c => c.Name).ToList(),
            Enrolments = enrolments.Data!,
            CategoryId = categoryId,
            Status = status
        });
    }
}
