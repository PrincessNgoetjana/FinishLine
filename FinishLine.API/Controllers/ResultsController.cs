using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FinishLine.API.Auth;
using FinishLine.API.Data;
using FinishLine.API.Dtos;
using FinishLine.API.Models;

namespace FinishLine.API.Controllers;

/// <summary>Race results. Organisers capture and correct results; participants view their own; leaderboards are public.</summary>
[ApiController]
[Produces("application/json")]
public class ResultsController : FinishLineControllerBase
{
    private readonly FinishLineContext _db;

    public ResultsController(FinishLineContext db)
    {
        _db = db;
    }

    /// <summary>Captures a finish result for a participant in a category.</summary>
    /// <remarks>
    /// Only the event's organiser can do this, and only after the event date.
    /// Finished results need FinishTime and Position; DNF/DSQ results do not.
    /// </remarks>
    /// <response code="201">Result captured.</response>
    /// <response code="400">Invalid details, the event has not happened yet, or the enrolment is cancelled.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Participant, or the event belongs to another organiser.</response>
    /// <response code="404">Category or enrolment not found.</response>
    /// <response code="409">A result already exists for this enrolment, or the position is taken.</response>
    [HttpPost("api/events/{eventId:int}/categories/{categoryId:int}/results")]
    [SessionAuthorize(UserRole.Organiser)]
    [ProducesResponseType(typeof(ResultResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(int eventId, int categoryId, [FromBody] CreateResultRequest request)
    {
        var category = await _db.Categories.Include(c => c.Event)
            .FirstOrDefaultAsync(c => c.CategoryID == categoryId && c.EventID == eventId);
        if (category == null) return NotFound(new { message = "Category not found for this event." });
        if (category.Event!.OrganiserID != CurrentUserId) return Forbidden("You can only capture results for your own events.");

        if (category.Event.EventDate > DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { message = "Results can only be captured after the event has taken place." });

        var enrolment = await _db.Enrolments.FirstOrDefaultAsync(e => e.EnrolmentID == request.EnrolmentId && e.CategoryID == categoryId);
        if (enrolment == null) return NotFound(new { message = "Enrolment not found in this category." });
        if (enrolment.Status == EnrolmentStatus.Cancelled)
            return BadRequest(new { message = "Cannot capture a result for a cancelled enrolment." });

        if (await _db.Results.AnyAsync(r => r.EnrolmentID == enrolment.EnrolmentID))
            return Conflict(new { message = "A result already exists for this enrolment. Use PUT /api/results/{resultId} to correct it." });

        var status = request.Status!.Value;
        var error = ValidateResult(status, request.FinishTime, request.Position);
        if (error != null) return BadRequest(new { message = error });

        int? position = status == ResultStatus.Finished ? request.Position : null;
        if (position.HasValue && await PositionTakenAsync(categoryId, position.Value, excludeResultId: null))
            return Conflict(new { message = $"Position {position} is already taken in this category." });

        var result = new Result
        {
            EnrolmentID = enrolment.EnrolmentID,
            Status = status,
            FinishTime = status == ResultStatus.Finished ? request.FinishTime : null,
            Position = position
        };
        _db.Results.Add(result);
        await _db.SaveChangesAsync();

        var saved = await WithDetails().FirstAsync(r => r.ResultID == result.ResultID);
        return Created($"/api/results/{saved.ResultID}", (await ToResponsesAsync([saved]))[0]);
    }

    /// <summary>Corrects a previously captured result.</summary>
    /// <response code="200">Updated result.</response>
    /// <response code="400">Invalid details.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Participant, or the event belongs to another organiser.</response>
    /// <response code="404">No result with this ID.</response>
    /// <response code="409">The position is already taken.</response>
    [HttpPut("api/results/{resultId:int}")]
    [SessionAuthorize(UserRole.Organiser)]
    [ProducesResponseType(typeof(ResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int resultId, [FromBody] UpdateResultRequest request)
    {
        var result = await WithDetails().FirstOrDefaultAsync(r => r.ResultID == resultId);
        if (result == null) return NotFound(new { message = "Result not found." });
        if (result.Enrolment!.Category!.Event!.OrganiserID != CurrentUserId)
            return Forbidden("You can only update results for your own events.");

        var status = request.Status!.Value;
        var error = ValidateResult(status, request.FinishTime, request.Position);
        if (error != null) return BadRequest(new { message = error });

        int? position = status == ResultStatus.Finished ? request.Position : null;
        if (position.HasValue && await PositionTakenAsync(result.Enrolment.CategoryID, position.Value, excludeResultId: resultId))
            return Conflict(new { message = $"Position {position} is already taken in this category." });

        result.Status = status;
        result.FinishTime = status == ResultStatus.Finished ? request.FinishTime : null;
        result.Position = position;
        await _db.SaveChangesAsync();
        return Ok((await ToResponsesAsync([result]))[0]);
    }

    /// <summary>Lists the results (leaderboard) for a category.</summary>
    /// <remarks>Finishers are listed by position, followed by DNF and DSQ.</remarks>
    /// <response code="200">The category's results.</response>
    /// <response code="404">No such category in this event.</response>
    [HttpGet("api/events/{eventId:int}/categories/{categoryId:int}/results")]
    [ProducesResponseType(typeof(IEnumerable<ResultResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetForCategory(int eventId, int categoryId)
    {
        if (!await _db.Categories.AnyAsync(c => c.CategoryID == categoryId && c.EventID == eventId))
            return NotFound(new { message = "Category not found for this event." });

        var results = await WithDetails().Where(r => r.Enrolment!.CategoryID == categoryId).ToListAsync();
        var ordered = results
            .OrderBy(r => r.Status)                       // Finished, DNF, DSQ
            .ThenBy(r => r.Position ?? int.MaxValue);
        return Ok(await ToResponsesAsync(ordered.ToList()));
    }

    /// <summary>Lists the logged-in participant's own results across all events.</summary>
    /// <response code="200">The participant's results.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Logged in as an Organiser.</response>
    [HttpGet("api/results/me")]
    [SessionAuthorize(UserRole.Participant)]
    [ProducesResponseType(typeof(IEnumerable<ResultResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMine()
    {
        var results = await WithDetails()
            .Where(r => r.Enrolment!.ParticipantID == CurrentUserId)
            .OrderByDescending(r => r.Enrolment!.Category!.Event!.EventDate)
            .ToListAsync();
        return Ok(await ToResponsesAsync(results));
    }

    private static string? ValidateResult(ResultStatus status, TimeSpan? finishTime, int? position)
    {
        if (status != ResultStatus.Finished) return null;
        if (finishTime == null || finishTime <= TimeSpan.Zero) return "A finish time greater than zero is required when Status is Finished.";
        if (position == null) return "A position is required when Status is Finished.";
        return null;
    }

    private Task<bool> PositionTakenAsync(int categoryId, int position, int? excludeResultId) =>
        _db.Results.AnyAsync(r => r.Enrolment!.CategoryID == categoryId
                               && r.Position == position
                               && (excludeResultId == null || r.ResultID != excludeResultId));

    private IQueryable<Result> WithDetails() =>
        _db.Results
           .Include(r => r.Enrolment).ThenInclude(e => e!.Participant)
           .Include(r => r.Enrolment).ThenInclude(e => e!.Category).ThenInclude(c => c!.Event);

    /// <summary>Maps results to responses, adding TotalFinishers (Finished results in each result's category).</summary>
    private async Task<List<ResultResponse>> ToResponsesAsync(IReadOnlyCollection<Result> results)
    {
        var categoryIds = results.Select(r => r.Enrolment!.CategoryID).Distinct().ToList();
        var finishers = await _db.Results
            .Where(r => r.Status == ResultStatus.Finished && categoryIds.Contains(r.Enrolment!.CategoryID))
            .GroupBy(r => r.Enrolment!.CategoryID)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

        return results.Select(r => ToResponse(r, finishers.GetValueOrDefault(r.Enrolment!.CategoryID))).ToList();
    }

    private static ResultResponse ToResponse(Result r, int totalFinishers) => new()
    {
        TotalFinishers = totalFinishers,
        ResultId = r.ResultID,
        EnrolmentId = r.EnrolmentID,
        ParticipantId = r.Enrolment?.ParticipantID ?? 0,
        ParticipantName = r.Enrolment?.Participant?.Name ?? string.Empty,
        EventId = r.Enrolment?.Category?.EventID ?? 0,
        EventName = r.Enrolment?.Category?.Event?.Name ?? string.Empty,
        EventDate = r.Enrolment?.Category?.Event?.EventDate ?? default,
        CategoryId = r.Enrolment?.CategoryID ?? 0,
        CategoryName = r.Enrolment?.Category?.Name ?? string.Empty,
        FinishTime = r.FinishTime,
        Position = r.Position,
        Status = r.Status
    };
}
