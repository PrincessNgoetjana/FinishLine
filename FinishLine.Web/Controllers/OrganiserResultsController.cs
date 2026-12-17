using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Infrastructure;
using FinishLine.Web.Models;
using FinishLine.Web.Models.Api;
using FinishLine.Web.Services;

namespace FinishLine.Web.Controllers;

/// <summary>
/// Results entry for one category of an organiser's event. Existing results are updated
/// (PUT /api/results/{id}) and new ones created (POST .../categories/{categoryId}/results).
/// The API checks the event date, the required fields and that positions are unique.
/// </summary>
[Route("Organiser/Events/{eventId:int}/Results")]
public class OrganiserResultsController : OrganiserControllerBase
{
    public OrganiserResultsController(FinishLineApiClient api) : base(api)
    {
    }

    /// <summary>The results form for a category (the first category when none is chosen).</summary>
    [HttpGet("")]
    public async Task<IActionResult> Index(int eventId, int? categoryId, CancellationToken ct)
    {
        var (model, failure) = await LoadPageAsync(eventId, categoryId, ct);
        return failure ?? View(model);
    }

    /// <summary>Saves every row that was changed. Rows without a status are skipped.</summary>
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(int eventId, int categoryId, [Bind(Prefix = "Rows")] List<ResultEntryRow> rows, CancellationToken ct)
    {
        rows ??= [];
        var failed = new Dictionary<int, string>(); // enrolment ID -> API message
        int saved = 0;

        if (ModelState.IsValid)
        {
            foreach (var row in rows.Where(r => r.Status.HasValue && r.IsChanged))
            {
                var finishTime = ParseTime(row.FinishTime);
                ApiResult result = row.ResultId is int resultId
                    ? await Api.UpdateResultAsync(resultId, new UpdateResultRequest
                        { FinishTime = finishTime, Position = row.Position, Status = row.Status }, ct)
                    : await Api.CaptureResultAsync(eventId, categoryId, new CreateResultRequest
                        { EnrolmentId = row.EnrolmentId, FinishTime = finishTime, Position = row.Position, Status = row.Status }, ct);

                // Session expired, not the owner, or the API is down: stop and show the usual page
                if (result.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    || (int)result.StatusCode >= 500)
                    return ApiFailure(result);

                if (result.Success) saved++;
                else failed[row.EnrolmentId] = result.ErrorMessage ?? "This result could not be saved.";
            }

            if (failed.Count == 0)
            {
                FlashSuccess(saved == 0 ? "Nothing to save - no results were changed." : $"Saved {saved} result{(saved == 1 ? "" : "s")}.");
                return RedirectToAction(nameof(Index), new { eventId, categoryId });
            }
        }

        // Show the page again: fresh data from the API, with the user's values kept on the rows that failed.
        // The rows may come back in a different order (and saved rows now have a result ID), so the
        // posted values and field errors are matched by enrolment instead of by row number.
        bool inputInvalid = !ModelState.IsValid;
        var fieldErrors = new List<(int EnrolmentId, string Field, string Message)>();
        for (int i = 0; i < rows.Count; i++)
        {
            foreach (var (key, entry) in ModelState.Where(kv => kv.Key.StartsWith($"Rows[{i}].", StringComparison.Ordinal)))
                foreach (var error in entry?.Errors.ToList() ?? [])
                    fieldErrors.Add((rows[i].EnrolmentId, key[(key.IndexOf('.') + 1)..], error.ErrorMessage));
        }
        foreach (var key in ModelState.Keys.Where(k => k.StartsWith("Rows", StringComparison.Ordinal)).ToList())
            ModelState.Remove(key);

        var (model, failure) = await LoadPageAsync(eventId, categoryId, ct);
        if (failure != null) return failure;

        var posted = rows.GroupBy(r => r.EnrolmentId).ToDictionary(g => g.Key, g => g.First());
        for (int i = 0; i < model!.Rows.Count; i++)
        {
            var row = model.Rows[i];
            bool keepInput = inputInvalid || failed.ContainsKey(row.EnrolmentId);
            if (keepInput && posted.TryGetValue(row.EnrolmentId, out var input))
            {
                row.FinishTime = input.FinishTime;
                row.Position = input.Position;
                row.Status = input.Status;
            }
            foreach (var error in fieldErrors.Where(e => e.EnrolmentId == row.EnrolmentId))
                ModelState.AddModelError($"Rows[{i}].{error.Field}", error.Message);
            if (failed.TryGetValue(row.EnrolmentId, out var message))
                ModelState.AddModelError($"Rows[{i}].Status", message);
        }

        if (inputInvalid)
            ModelState.AddModelError(string.Empty, "Some results need fixing. See the highlighted rows.");

        if (failed.Count > 0)
        {
            var summary = saved > 0 ? $"Saved {saved} result{(saved == 1 ? "" : "s")}, but " : "";
            ModelState.AddModelError(string.Empty,
                $"{summary}{failed.Count} result{(failed.Count == 1 ? "" : "s")} could not be saved. See the highlighted rows.");
        }
        return View(model);
    }

    /// <summary>Loads the event, its categories, the chosen category's enrolments and its leaderboard.</summary>
    private async Task<(ResultsEntryViewModel? Model, IActionResult? Failure)> LoadPageAsync(int eventId, int? categoryId, CancellationToken ct)
    {
        var (ev, failure) = await LoadOwnEventAsync(eventId, ct);
        if (failure != null) return (null, failure);

        var categories = await Api.GetCategoriesAsync(eventId, ct);
        if (!categories.Success) return (null, ApiFailure(categories));

        var model = new ResultsEntryViewModel
        {
            Event = ev!,
            Categories = categories.Data!.OrderBy(c => c.DistanceKm).ThenBy(c => c.Name).ToList()
        };
        if (model.Categories.Count == 0) return (model, null);

        var category = categoryId is null
            ? model.Categories[0]
            : model.Categories.FirstOrDefault(c => c.CategoryId == categoryId);
        if (category == null) return (null, NotFound());
        model.Category = category;

        var enrolments = await Api.GetEventEnrolmentsAsync(eventId, ct);
        if (!enrolments.Success) return (null, ApiFailure(enrolments));

        var leaderboard = await Api.GetCategoryResultsAsync(eventId, category.CategoryId, ct);
        if (!leaderboard.Success) return (null, ApiFailure(leaderboard));
        model.Leaderboard = leaderboard.Data!;

        var resultsByEnrolment = leaderboard.Data!.ToDictionary(r => r.EnrolmentId);
        model.Rows = enrolments.Data!
            .Where(e => e.CategoryId == category.CategoryId && e.Status == EnrolmentStatus.Registered)
            .Select(e =>
            {
                resultsByEnrolment.TryGetValue(e.EnrolmentId, out var r);
                var time = r?.FinishTime is null ? null : DisplayFormat.RaceTime(r.FinishTime);
                return new ResultEntryRow
                {
                    EnrolmentId = e.EnrolmentId,
                    ParticipantName = e.ParticipantName,
                    ResultId = r?.ResultId,
                    FinishTime = time,
                    Position = r?.Position,
                    Status = r?.Status,
                    OriginalFinishTime = time,
                    OriginalPosition = r?.Position,
                    OriginalStatus = r?.Status
                };
            })
            // Captured results first (by position), then the rest by name
            .OrderBy(r => r.Position ?? int.MaxValue).ThenBy(r => r.ParticipantName)
            .ToList();

        return (model, null);
    }

    // "1:02:03" or "01:02:03" -> TimeSpan; the view model's regex has already checked the format
    private static TimeSpan? ParseTime(string? value) =>
        TimeSpan.TryParseExact(value?.Trim(), [@"h\:mm\:ss", @"hh\:mm\:ss"], CultureInfo.InvariantCulture, out var time)
            ? time
            : null;
}
