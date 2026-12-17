using System.ComponentModel.DataAnnotations;
using FinishLine.Web.Infrastructure;
using FinishLine.Web.Models.Api;

namespace FinishLine.Web.Models;

/// <summary>Organiser dashboard and My Events: the organiser's events (GET /api/events/mine) plus summary figures.</summary>
public class OrganiserDashboardViewModel
{
    public IReadOnlyList<EventResponse> Events { get; set; } = [];

    public int TotalEvents => Events.Count;
    public int TotalEnrolments => Events.Sum(e => e.EnrolmentCount);
    public int UpcomingCount => Events.Count(IsUpcoming);

    /// <summary>The soonest event that has not happened yet.</summary>
    public EventResponse? NextEvent => Events.Where(IsUpcoming).OrderBy(e => e.EventDate).FirstOrDefault();

    /// <summary>Upcoming events first (soonest first), then past events (most recent first).</summary>
    public IReadOnlyList<EventResponse> OrderedEvents => Events
        .Where(IsUpcoming).OrderBy(e => e.EventDate)
        .Concat(Events.Where(e => !IsUpcoming(e)).OrderByDescending(e => e.EventDate))
        .ToList();

    /// <summary>An event on today's date still counts as upcoming.</summary>
    public static bool IsUpcoming(EventResponse ev) => ev.EventDate >= DisplayFormat.Today;
}

/// <summary>Enrolments page for one event, with category and status filters (GET /api/events/{id}/enrolments).</summary>
public class EventEnrolmentsViewModel
{
    public EventResponse Event { get; set; } = new();
    public IReadOnlyList<CategoryResponse> Categories { get; set; } = [];

    /// <summary>Every enrolment in the event (the counts ignore the filters).</summary>
    public IReadOnlyList<EnrolmentResponse> Enrolments { get; set; } = [];

    /// <summary>Filter: only this category.</summary>
    public int? CategoryId { get; set; }

    /// <summary>Filter: only Registered or only Cancelled.</summary>
    public EnrolmentStatus? Status { get; set; }

    public bool IsFiltered => CategoryId.HasValue || Status.HasValue;

    /// <summary>The enrolments shown in the table, ordered by category and then name.</summary>
    public IReadOnlyList<EnrolmentResponse> Filtered => Enrolments
        .Where(e => CategoryId == null || e.CategoryId == CategoryId)
        .Where(e => Status == null || e.Status == Status)
        .OrderBy(e => e.CategoryName).ThenBy(e => e.ParticipantName)
        .ToList();

    public int RegisteredCount => Enrolments.Count(e => e.Status == EnrolmentStatus.Registered);
    public int CancelledCount => Enrolments.Count(e => e.Status == EnrolmentStatus.Cancelled);
}

/// <summary>One participant's row on the results entry form.</summary>
public class ResultEntryRow
{
    public int EnrolmentId { get; set; }
    public string ParticipantName { get; set; } = string.Empty;

    /// <summary>Set when a result has already been captured (it is then updated instead of created).</summary>
    public int? ResultId { get; set; }

    /// <summary>Finish time as hh:mm:ss.</summary>
    [RegularExpression(@"^\d{1,2}:[0-5]\d:[0-5]\d$", ErrorMessage = "Use hh:mm:ss, e.g. 00:45:30.")]
    [Display(Name = "Finish time")]
    public string? FinishTime { get; set; }

    [Range(1, 100000, ErrorMessage = "Position must be 1 or more.")]
    public int? Position { get; set; }

    /// <summary>Null means "no result yet" - the row is skipped when saving.</summary>
    public ResultStatus? Status { get; set; }

    // The values loaded from the API, so unchanged rows are not sent again
    public string? OriginalFinishTime { get; set; }
    public int? OriginalPosition { get; set; }
    public ResultStatus? OriginalStatus { get; set; }

    public bool IsChanged =>
        Status != OriginalStatus || Position != OriginalPosition ||
        !string.Equals(FinishTime?.Trim() ?? "", OriginalFinishTime ?? "", StringComparison.Ordinal);
}

public class ResultsEntryViewModel
{
    public EventResponse Event { get; set; } = new();
    public IReadOnlyList<CategoryResponse> Categories { get; set; } = [];
    public CategoryResponse Category { get; set; } = new();

    public List<ResultEntryRow> Rows { get; set; } = [];
    public IReadOnlyList<ResultResponse> Leaderboard { get; set; } = [];

    /// <summary>Results can only be captured once the event date has arrived (the API checks this too).</summary>
    public bool EventHasHappened => Event.EventDate <= DisplayFormat.Today;
}
