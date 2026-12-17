using System.Net;
using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Models;
using FinishLine.Web.Models.Api;
using FinishLine.Web.Services;

namespace FinishLine.Web.Controllers;

/// <summary>
/// Organiser dashboard and event management: create, edit (with banner upload) and delete.
/// The API checks ownership and validates every change; this controller shows its messages.
/// </summary>
[Route("Organiser")]
public class OrganiserController : OrganiserControllerBase
{
    // A little over the API's 5 MB image limit, so the API (not Kestrel) gives the "too large" message
    private const int MaxUploadBytes = 6 * 1024 * 1024;

    public OrganiserController(FinishLineApiClient api) : base(api)
    {
    }

    // ---------- Dashboard and My Events ----------

    /// <summary>The organiser's start page: summary figures and their events (GET /api/events/mine).</summary>
    [HttpGet("", Order = 1)] // /Organiser also opens the dashboard; links use /Organiser/Dashboard
    [HttpGet("Dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var result = await Api.GetMyEventsAsync(ct);
        if (!result.Success) return ApiFailure(result);

        return View(new OrganiserDashboardViewModel { Events = result.Data! });
    }

    /// <summary>My Events: every event with links to edit it and manage its categories, enrolments and results.</summary>
    [HttpGet("Events")]
    public async Task<IActionResult> Events(CancellationToken ct)
    {
        var result = await Api.GetMyEventsAsync(ct);
        if (!result.Success) return ApiFailure(result);

        return View(new OrganiserDashboardViewModel { Events = result.Data! });
    }

    // ---------- Create ----------

    [HttpGet("Events/Create")]
    public IActionResult CreateEvent() => View("EventForm", new EventFormViewModel());

    /// <summary>
    /// Creates the event (POST /api/events), then uploads the banner if one was chosen
    /// (POST /api/events/{id}/banner). A failed banner upload keeps the event and shows a warning.
    /// </summary>
    [HttpPost("Events/Create")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<IActionResult> CreateEvent(EventFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("EventForm", model);

        var created = await Api.CreateEventAsync(ToRequest(model), ct);
        if (created.StatusCode == HttpStatusCode.BadRequest)
        {
            AddApiErrors(created, model);
            return View("EventForm", model);
        }
        if (!created.Success) return ApiFailure(created);

        var ev = created.Data!;
        if (await TryUploadBannerAsync(ev.EventId, model.Banner, ct))
            FlashSuccess($"\"{ev.Name}\" has been created. Now add its categories so participants can enrol.");

        return RedirectToAction("Index", "OrganiserCategories", new { eventId = ev.EventId });
    }

    // ---------- Edit ----------

    [HttpGet("Events/{id:int}/Edit")]
    public async Task<IActionResult> EditEvent(int id, CancellationToken ct)
    {
        var (ev, failure) = await LoadOwnEventAsync(id, ct);
        if (failure != null) return failure;

        return View("EventForm", new EventFormViewModel
        {
            EventId = ev!.EventId,
            Name = ev.Name,
            Description = ev.Description,
            EventDate = ev.EventDate,
            Location = ev.Location,
            DistanceKm = ev.DistanceKm,
            EventType = ev.EventType,
            BannerImageUrl = ev.BannerImageUrl
        });
    }

    /// <summary>Saves the changes (PUT /api/events/{id}) and replaces the banner if a new one was chosen.</summary>
    [HttpPost("Events/{id:int}/Edit")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<IActionResult> EditEvent(int id, EventFormViewModel model, CancellationToken ct)
    {
        model.EventId = id;
        if (!ModelState.IsValid) return View("EventForm", model);

        var updated = await Api.UpdateEventAsync(id, ToRequest(model), ct);
        if (updated.StatusCode == HttpStatusCode.BadRequest)
        {
            AddApiErrors(updated, model);
            return View("EventForm", model);
        }
        if (!updated.Success) return ApiFailure(updated);

        if (await TryUploadBannerAsync(id, model.Banner, ct))
            FlashSuccess($"\"{updated.Data!.Name}\" has been updated.");

        return RedirectToAction(nameof(Events));
    }

    // ---------- Delete ----------

    /// <summary>Deletes the event with its categories, enrolments and results (DELETE /api/events/{id}).</summary>
    [HttpPost("Events/{id:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteEvent(int id, CancellationToken ct)
    {
        var result = await Api.DeleteEventAsync(id, ct);
        if (result.StatusCode == HttpStatusCode.NotFound)
        {
            FlashInfo("That event had already been deleted.");
            return RedirectToAction(nameof(Events));
        }
        if (!result.Success) return ApiFailure(result, RedirectToAction(nameof(Events)));

        FlashSuccess("The event has been deleted.");
        return RedirectToAction(nameof(Events));
    }

    // ---------- Helpers ----------

    /// <summary>
    /// Uploads the banner, if one was chosen (MVC -> API -> Azure Blob Storage).
    /// Returns false when the upload failed: the event is kept and a warning explains what happened.
    /// </summary>
    private async Task<bool> TryUploadBannerAsync(int eventId, IFormFile? banner, CancellationToken ct)
    {
        if (banner == null || banner.Length == 0) return true;

        var upload = await Api.UploadEventBannerAsync(eventId, banner, ct);
        if (upload.Success) return true;

        FlashWarning($"The event was saved, but the banner could not be uploaded: {upload.ErrorMessage} " +
                     "You can try again from Edit event.");
        return false;
    }

    private static EventRequest ToRequest(EventFormViewModel model) => new()
    {
        Name = model.Name.Trim(),
        Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
        EventDate = model.EventDate,
        Location = model.Location.Trim(),
        DistanceKm = model.DistanceKm,
        EventType = model.EventType
    };
}
