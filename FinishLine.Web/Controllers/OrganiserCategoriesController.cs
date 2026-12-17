using System.Net;
using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Models;
using FinishLine.Web.Models.Api;
using FinishLine.Web.Services;

namespace FinishLine.Web.Controllers;

/// <summary>
/// Categories of one of the organiser's events: list, add, edit and delete
/// (/api/events/{eventId}/categories). The API checks ownership and capacity rules.
/// </summary>
[Route("Organiser/Events/{eventId:int}/Categories")]
public class OrganiserCategoriesController : OrganiserControllerBase
{
    public OrganiserCategoriesController(FinishLineApiClient api) : base(api)
    {
    }

    /// <summary>The categories with the "add category" form.</summary>
    [HttpGet("")]
    public Task<IActionResult> Index(int eventId, CancellationToken ct) =>
        ShowPageAsync(eventId, new CategoryFormViewModel(), ct);

    /// <summary>The categories with the form filled in for one category.</summary>
    [HttpGet("{categoryId:int}/Edit")]
    public async Task<IActionResult> Edit(int eventId, int categoryId, CancellationToken ct)
    {
        var category = await Api.GetCategoryAsync(eventId, categoryId, ct);
        if (!category.Success) return ApiFailure(category);

        return await ShowPageAsync(eventId, new CategoryFormViewModel
        {
            CategoryId = categoryId,
            Name = category.Data!.Name,
            DistanceKm = category.Data.DistanceKm,
            MaxParticipants = category.Data.MaxParticipants
        }, ct);
    }

    /// <summary>Adds a category (POST /api/events/{eventId}/categories).</summary>
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int eventId, [Bind(Prefix = "Form")] CategoryFormViewModel form, CancellationToken ct)
    {
        form.CategoryId = null;
        if (!ModelState.IsValid) return await ShowPageAsync(eventId, form, ct);

        var result = await Api.CreateCategoryAsync(eventId, ToRequest(form), ct);
        if (result.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            AddApiErrors(result, form, "Form");
            return await ShowPageAsync(eventId, form, ct);
        }
        if (!result.Success) return ApiFailure(result);

        FlashSuccess($"Category \"{result.Data!.Name}\" has been added.");
        return RedirectToAction(nameof(Index), new { eventId });
    }

    /// <summary>
    /// Saves changes to a category (PUT /api/events/{eventId}/categories/{categoryId}).
    /// The API refuses a maximum below the number already enrolled.
    /// </summary>
    [HttpPost("{categoryId:int}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int eventId, int categoryId, [Bind(Prefix = "Form")] CategoryFormViewModel form, CancellationToken ct)
    {
        form.CategoryId = categoryId;
        if (!ModelState.IsValid) return await ShowPageAsync(eventId, form, ct);

        var result = await Api.UpdateCategoryAsync(eventId, categoryId, ToRequest(form), ct);
        if (result.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            AddApiErrors(result, form, "Form");
            return await ShowPageAsync(eventId, form, ct);
        }
        if (!result.Success) return ApiFailure(result);

        FlashSuccess($"Category \"{result.Data!.Name}\" has been updated.");
        return RedirectToAction(nameof(Index), new { eventId });
    }

    /// <summary>Deletes a category with its enrolments and results (DELETE /api/events/{eventId}/categories/{categoryId}).</summary>
    [HttpPost("{categoryId:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int eventId, int categoryId, CancellationToken ct)
    {
        var backToList = RedirectToAction(nameof(Index), new { eventId });

        var result = await Api.DeleteCategoryAsync(eventId, categoryId, ct);
        if (result.StatusCode == HttpStatusCode.NotFound)
        {
            FlashInfo("That category had already been deleted.");
            return backToList;
        }
        if (!result.Success) return ApiFailure(result, backToList);

        FlashSuccess("The category has been deleted.");
        return backToList;
    }

    /// <summary>Loads the event and its categories and shows the page with the given form.</summary>
    private async Task<IActionResult> ShowPageAsync(int eventId, CategoryFormViewModel form, CancellationToken ct)
    {
        var (ev, failure) = await LoadOwnEventAsync(eventId, ct);
        if (failure != null) return failure;

        var categories = await Api.GetCategoriesAsync(eventId, ct);
        if (!categories.Success) return ApiFailure(categories);

        return View("Index", new CategoriesPageViewModel
        {
            Event = ev!,
            Categories = categories.Data!.OrderBy(c => c.DistanceKm).ThenBy(c => c.Name).ToList(),
            Form = form
        });
    }

    private static CategoryRequest ToRequest(CategoryFormViewModel form) => new()
    {
        Name = form.Name.Trim(),
        DistanceKm = form.DistanceKm,
        MaxParticipants = form.MaxParticipants
    };
}
