using FinishLine.Web.Infrastructure;
using FinishLine.Web.Models.Api;

namespace FinishLine.Web.Models;

/// <summary>My Enrolments page, split into upcoming and past events.</summary>
public class MyEnrolmentsViewModel
{
    public IReadOnlyList<EnrolmentResponse> Enrolments { get; set; } = [];

    /// <summary>Events today or later, soonest first.</summary>
    public IEnumerable<EnrolmentResponse> Upcoming => Enrolments
        .Where(e => e.EventDate >= DisplayFormat.Today)
        .OrderBy(e => e.EventDate);

    /// <summary>Events that have already taken place, most recent first.</summary>
    public IEnumerable<EnrolmentResponse> Past => Enrolments
        .Where(e => e.EventDate < DisplayFormat.Today)
        .OrderByDescending(e => e.EventDate);
}

/// <summary>My Results page: race history plus summary figures.</summary>
public class MyResultsViewModel
{
    public IReadOnlyList<ResultResponse> Results { get; set; } = [];

    private IEnumerable<ResultResponse> Finished => Results.Where(r => r.Status == ResultStatus.Finished);

    /// <summary>Races the participant finished (DNF and DSQ are not counted).</summary>
    public int RacesCompleted => Finished.Count();

    /// <summary>The finished result with the best (lowest) position, if any.</summary>
    public ResultResponse? BestPosition => Finished
        .Where(r => r.Position.HasValue)
        .OrderBy(r => r.Position)
        .FirstOrDefault();

    /// <summary>The finished result with the quickest finish time, if any.</summary>
    public ResultResponse? FastestTime => Finished
        .Where(r => r.FinishTime.HasValue)
        .OrderBy(r => r.FinishTime)
        .FirstOrDefault();
}
