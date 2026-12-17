using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Infrastructure;
using FinishLine.Web.Models;
using FinishLine.Web.Models.Api;
using FinishLine.Web.Services;

namespace FinishLine.Web.Controllers;

/// <summary>Pages for Participants: their enrolments and race results. Every action needs a Participant.</summary>
[RequireRole(UserRole.Participant)]
public class ParticipantController : FinishLineControllerBase
{
    private readonly FinishLineApiClient _api;

    public ParticipantController(FinishLineApiClient api)
    {
        _api = api;
    }

    /// <summary>The participant's enrolments, split into upcoming and past events (GET /api/enrolments/me).</summary>
    [HttpGet]
    public async Task<IActionResult> Enrolments(CancellationToken ct)
    {
        var result = await _api.GetMyEnrolmentsAsync(ct);
        if (!result.Success) return ApiFailure(result);

        return View(new MyEnrolmentsViewModel { Enrolments = result.Data! });
    }

    /// <summary>
    /// Cancels one of the participant's enrolments (DELETE /api/enrolments/{id}).
    /// The API refuses (409) if a result has already been captured.
    /// </summary>
    /// <param name="id">The enrolment ID.</param>
    /// <param name="ct">Cancelled if the user leaves the page.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelEnrolment(int id, CancellationToken ct)
    {
        var backToList = RedirectToAction(nameof(Enrolments));

        var result = await _api.CancelEnrolmentAsync(id, ct);
        if (result.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            FlashError(result.ErrorMessage ?? "That enrolment could not be found.");
            return backToList;
        }
        if (!result.Success) return ApiFailure(result, backToList);

        FlashSuccess("Your enrolment has been cancelled.");
        return backToList;
    }

    /// <summary>The participant's race history with summary figures (GET /api/results/me).</summary>
    [HttpGet]
    public async Task<IActionResult> Results(CancellationToken ct)
    {
        var result = await _api.GetMyResultsAsync(ct);
        if (!result.Success) return ApiFailure(result);

        return View(new MyResultsViewModel { Results = result.Data!.OrderByDescending(r => r.EventDate).ToList() });
    }
}
