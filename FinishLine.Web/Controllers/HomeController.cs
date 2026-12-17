using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Infrastructure;
using FinishLine.Web.Models;
using FinishLine.Web.Services;

namespace FinishLine.Web.Controllers;

/// <summary>Public home page: upcoming events with filters (GET /api/events).</summary>
public class HomeController : FinishLineControllerBase
{
    private readonly FinishLineApiClient _api;

    public HomeController(FinishLineApiClient api)
    {
        _api = api;
    }

    /// <summary>
    /// Lists upcoming events, soonest first. The filters are sent to the API as query parameters
    /// and kept in this page's query string so the results can be bookmarked or shared.
    /// </summary>
    /// <param name="filter">Location, event type and date range from the query string.</param>
    /// <param name="ct">Cancelled if the user leaves the page.</param>
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] EventFilterViewModel filter, CancellationToken ct)
    {
        var model = new EventListViewModel { Filter = filter };

        // e.g. ?fromDate=tomorrow or ?eventType=Swim: the bad value is left out and the user is told
        if (!ModelState.IsValid)
            ViewData["FilterError"] = "Some of the filter values were not valid, so they were ignored.";

        if (filter.FromDate.HasValue && filter.ToDate.HasValue && filter.FromDate > filter.ToDate)
        {
            ViewData["FilterError"] = "The 'From' date must be on or before the 'To' date.";
            return View(model);
        }

        // Only upcoming events: never ask the API for anything before today
        var today = DisplayFormat.Today;
        var fromDate = filter.FromDate.HasValue && filter.FromDate > today ? filter.FromDate : today;

        var result = await _api.GetEventsAsync(filter.Location, filter.EventType, fromDate, filter.ToDate, ct);
        if (!result.Success)
        {
            // The home page still shows (hero and filters) with a friendly message instead of an error page
            ViewData["LoadError"] = result.ErrorMessage;
            return View(model);
        }

        model.Events = result.Data!.OrderBy(e => e.EventDate).ThenBy(e => e.Name).ToList();
        return View(model);
    }
}
