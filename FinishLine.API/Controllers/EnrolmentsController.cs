using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FinishLine.API.Auth;
using FinishLine.API.Data;
using FinishLine.API.Dtos;
using FinishLine.API.Models;

namespace FinishLine.API.Controllers;

/// <summary>Event enrolments. Participants enrol and cancel; organisers view enrolments for their own events.</summary>
[ApiController]
[Produces("application/json")]
public class EnrolmentsController : FinishLineControllerBase
{
    private readonly FinishLineContext _db;

    public EnrolmentsController(FinishLineContext db)
    {
        _db = db;
    }

    /// <summary>Enrols the logged-in participant in a category of an event.</summary>
    /// <remarks>
    /// Records the link between the participant, the event and the selected category.
    /// A participant can hold one active enrolment per event. A cancelled enrolment can be re-activated by enrolling again.
    /// </remarks>
    /// <response code="201">Enrolled.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="400">The event has already taken place.</response>
    /// <response code="403">Logged in as an Organiser.</response>
    /// <response code="404">No such category in this event.</response>
    /// <response code="409">Already enrolled in this event, or the category is full.</response>
    [HttpPost("api/events/{eventId:int}/categories/{categoryId:int}/enrolments")]
    [SessionAuthorize(UserRole.Participant)]
    [ProducesResponseType(typeof(EnrolmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Enrol(int eventId, int categoryId)
    {
        var category = await _db.Categories.Include(c => c.Enrolments).Include(c => c.Event)
            .FirstOrDefaultAsync(c => c.CategoryID == categoryId && c.EventID == eventId);
        if (category == null) return NotFound(new { message = "Category not found for this event." });

        // An event on today's date can still be entered; only events that have passed are closed
        if (category.Event!.EventDate < DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { message = "This event has already taken place, so enrolment is closed." });

        bool enrolledInEvent = await _db.Enrolments.AnyAsync(e =>
            e.ParticipantID == CurrentUserId &&
            e.Status == EnrolmentStatus.Registered &&
            e.Category!.EventID == eventId);
        if (enrolledInEvent)
            return Conflict(new { message = "You are already enrolled in this event." });

        int registered = category.Enrolments.Count(e => e.Status == EnrolmentStatus.Registered);
        if (registered >= category.MaxParticipants)
            return Conflict(new { message = "This category is full." });

        var enrolment = category.Enrolments.FirstOrDefault(e => e.ParticipantID == CurrentUserId);
        if (enrolment != null)
        {
            // Re-activate a previously cancelled enrolment (one row per participant per category)
            enrolment.Status = EnrolmentStatus.Registered;
            enrolment.EnrolmentDate = DateTime.UtcNow;
        }
        else
        {
            enrolment = new Enrolment
            {
                ParticipantID = CurrentUserId,
                CategoryID = categoryId,
                EnrolmentDate = DateTime.UtcNow,
                Status = EnrolmentStatus.Registered
            };
            _db.Enrolments.Add(enrolment);
        }

        await _db.SaveChangesAsync();

        var saved = await WithDetails().FirstAsync(e => e.EnrolmentID == enrolment.EnrolmentID);
        return Created($"/api/enrolments/{saved.EnrolmentID}", ToResponse(saved));
    }

    /// <summary>Cancels one of the logged-in participant's own enrolments.</summary>
    /// <remarks>The enrolment is kept with status "Cancelled". It cannot be cancelled once a result has been captured.</remarks>
    /// <response code="204">Cancelled.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Organiser, or the enrolment belongs to someone else.</response>
    /// <response code="404">No enrolment with this ID.</response>
    /// <response code="409">A result has already been captured.</response>
    [HttpDelete("api/enrolments/{enrolmentId:int}")]
    [SessionAuthorize(UserRole.Participant)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int enrolmentId)
    {
        var enrolment = await _db.Enrolments.FindAsync(enrolmentId);
        if (enrolment == null) return NotFound(new { message = "Enrolment not found." });
        if (enrolment.ParticipantID != CurrentUserId) return Forbidden("You can only cancel your own enrolments.");

        if (await _db.Results.AnyAsync(r => r.EnrolmentID == enrolmentId))
            return Conflict(new { message = "This enrolment already has a result and cannot be cancelled." });

        enrolment.Status = EnrolmentStatus.Cancelled;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Lists the logged-in participant's own enrolments.</summary>
    /// <response code="200">The participant's enrolments.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Logged in as an Organiser.</response>
    [HttpGet("api/enrolments/me")]
    [SessionAuthorize(UserRole.Participant)]
    [ProducesResponseType(typeof(IEnumerable<EnrolmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMine()
    {
        var enrolments = await WithDetails()
            .Where(e => e.ParticipantID == CurrentUserId)
            .OrderByDescending(e => e.Category!.Event!.EventDate)
            .ToListAsync();
        return Ok(enrolments.Select(ToResponse));
    }

    /// <summary>Lists all enrolments for one of the logged-in organiser's events, with participant details.</summary>
    /// <response code="200">The event's enrolments.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Participant, or the event belongs to another organiser.</response>
    /// <response code="404">No event with this ID.</response>
    [HttpGet("api/events/{eventId:int}/enrolments")]
    [SessionAuthorize(UserRole.Organiser)]
    [ProducesResponseType(typeof(IEnumerable<EnrolmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetForEvent(int eventId)
    {
        var ev = await _db.Events.FindAsync(eventId);
        if (ev == null) return NotFound(new { message = "Event not found." });
        if (ev.OrganiserID != CurrentUserId) return Forbidden("You can only view enrolments for your own events.");

        var enrolments = await WithDetails()
            .Where(e => e.Category!.EventID == eventId)
            .OrderBy(e => e.Category!.Name).ThenBy(e => e.Participant!.Name)
            .ToListAsync();
        return Ok(enrolments.Select(ToResponse));
    }

    private IQueryable<Enrolment> WithDetails() =>
        _db.Enrolments
           .Include(e => e.Participant)
           .Include(e => e.Category).ThenInclude(c => c!.Event);

    private static EnrolmentResponse ToResponse(Enrolment e) => new()
    {
        EnrolmentId = e.EnrolmentID,
        ParticipantId = e.ParticipantID,
        ParticipantName = e.Participant?.Name ?? string.Empty,
        ParticipantEmail = e.Participant?.Email ?? string.Empty,
        EventId = e.Category?.EventID ?? 0,
        EventName = e.Category?.Event?.Name ?? string.Empty,
        EventDate = e.Category?.Event?.EventDate ?? default,
        CategoryId = e.CategoryID,
        CategoryName = e.Category?.Name ?? string.Empty,
        EnrolmentDate = e.EnrolmentDate,
        Status = e.Status
    };
}
