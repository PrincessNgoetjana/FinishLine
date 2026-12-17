using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FinishLine.API.Auth;
using FinishLine.API.Data;
using FinishLine.API.Dtos;
using FinishLine.API.Models;
using FinishLine.API.Services;

namespace FinishLine.API.Controllers;

/// <summary>Race events. Anyone can view; only Organisers can create, update and delete their own events.</summary>
[ApiController]
[Route("api/events")]
[Produces("application/json")]
public class EventsController : FinishLineControllerBase
{
    private readonly FinishLineContext _db;
    private readonly IBlobStorageService _blobs;
    private readonly ILogger<EventsController> _logger;

    public EventsController(FinishLineContext db, IBlobStorageService blobs, ILogger<EventsController> logger)
    {
        _db = db;
        _blobs = blobs;
        _logger = logger;
    }

    /// <summary>Lists all events, with optional filters.</summary>
    /// <param name="location">Part of the location, e.g. "Pretoria".</param>
    /// <param name="eventType">Run, Walk or Cycle.</param>
    /// <param name="fromDate">Only events on or after this date (yyyy-MM-dd).</param>
    /// <param name="toDate">Only events on or before this date (yyyy-MM-dd).</param>
    /// <response code="200">List of events, soonest first.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<EventResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] string? location, [FromQuery] EventType? eventType,
                                            [FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate)
    {
        var query = WithDetails();

        if (!string.IsNullOrWhiteSpace(location)) query = query.Where(e => e.Location.Contains(location));
        if (eventType.HasValue) query = query.Where(e => e.EventType == eventType.Value);
        if (fromDate.HasValue) query = query.Where(e => e.EventDate >= fromDate.Value);
        if (toDate.HasValue) query = query.Where(e => e.EventDate <= toDate.Value);

        var events = await query.OrderBy(e => e.EventDate).ToListAsync();
        return Ok(events.Select(ToResponse));
    }

    /// <summary>Lists the events owned by the logged-in organiser.</summary>
    /// <response code="200">The organiser's events.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Logged in as a Participant.</response>
    [HttpGet("mine")]
    [SessionAuthorize(UserRole.Organiser)]
    [ProducesResponseType(typeof(IEnumerable<EventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMine()
    {
        var events = await WithDetails()
            .Where(e => e.OrganiserID == CurrentUserId)
            .OrderBy(e => e.EventDate).ToListAsync();
        return Ok(events.Select(ToResponse));
    }

    /// <summary>Gets the full details of one event.</summary>
    /// <response code="200">The event.</response>
    /// <response code="404">No event with this ID.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var ev = await WithDetails()
            .FirstOrDefaultAsync(e => e.EventID == id);
        return ev == null ? NotFound(new { message = "Event not found." }) : Ok(ToResponse(ev));
    }

    /// <summary>Creates a new event owned by the logged-in organiser.</summary>
    /// <response code="201">Event created.</response>
    /// <response code="400">Invalid details.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Logged in as a Participant.</response>
    [HttpPost]
    [SessionAuthorize(UserRole.Organiser)]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] EventRequest request)
    {
        var ev = new Event { OrganiserID = CurrentUserId };
        Apply(ev, request);
        _db.Events.Add(ev);
        await _db.SaveChangesAsync();

        await _db.Entry(ev).Reference(e => e.Organiser).LoadAsync();
        return CreatedAtAction(nameof(GetById), new { id = ev.EventID }, ToResponse(ev));
    }

    /// <summary>Updates an event owned by the logged-in organiser.</summary>
    /// <response code="200">Updated event.</response>
    /// <response code="400">Invalid details.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Participant, or the event belongs to another organiser.</response>
    /// <response code="404">No event with this ID.</response>
    [HttpPut("{id:int}")]
    [SessionAuthorize(UserRole.Organiser)]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromBody] EventRequest request)
    {
        var ev = await WithDetails()
            .FirstOrDefaultAsync(e => e.EventID == id);
        if (ev == null) return NotFound(new { message = "Event not found." });
        if (ev.OrganiserID != CurrentUserId) return Forbidden("You can only update your own events.");

        Apply(ev, request);
        await _db.SaveChangesAsync();
        return Ok(ToResponse(ev));
    }

    /// <summary>Deletes an event owned by the logged-in organiser.</summary>
    /// <remarks>Also deletes the event's categories, enrolments and results.</remarks>
    /// <response code="204">Event deleted.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Participant, or the event belongs to another organiser.</response>
    /// <response code="404">No event with this ID.</response>
    [HttpDelete("{id:int}")]
    [SessionAuthorize(UserRole.Organiser)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var ev = await _db.Events.FindAsync(id);
        if (ev == null) return NotFound(new { message = "Event not found." });
        if (ev.OrganiserID != CurrentUserId) return Forbidden("You can only delete your own events.");

        var bannerUrl = ev.BannerImageUrl;
        _db.Events.Remove(ev);
        await _db.SaveChangesAsync();
        await _blobs.TryDeleteAsync(bannerUrl, _logger);
        return NoContent();
    }

    /// <summary>Uploads or replaces the banner image of an event owned by the logged-in organiser.</summary>
    /// <remarks>
    /// Send the image as multipart/form-data in a field called <c>file</c>. JPG, PNG or WebP, at most 5 MB.
    /// The image is stored in Azure Blob Storage; any previous banner is deleted.
    /// </remarks>
    /// <param name="id">The event ID.</param>
    /// <param name="file">The banner image.</param>
    /// <param name="ct">Cancelled if the client disconnects.</param>
    /// <response code="200">Banner saved; returns the updated event with its BannerImageUrl.</response>
    /// <response code="400">No file, wrong file type, or larger than 5 MB.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Participant, or the event belongs to another organiser.</response>
    /// <response code="404">No event with this ID.</response>
    /// <response code="503">Image storage is unavailable.</response>
    [HttpPost("{id:int}/banner")]
    [SessionAuthorize(UserRole.Organiser)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> UploadBanner(int id, IFormFile? file, CancellationToken ct)
    {
        var ev = await WithDetails()
            .FirstOrDefaultAsync(e => e.EventID == id, ct);
        if (ev == null) return NotFound(new { message = "Event not found." });
        if (ev.OrganiserID != CurrentUserId) return Forbidden("You can only change the banner of your own events.");

        var error = ImageUploadRules.Validate(file, out var extension, out var contentType);
        if (error != null) return BadRequest(new { message = error });

        string newUrl;
        try
        {
            await using var stream = file!.OpenReadStream();
            newUrl = await _blobs.UploadAsync(stream, "banner", extension, contentType, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Banner upload failed for event {EventId}", id);
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "Image storage is unavailable right now. Please try again later." });
        }

        var oldUrl = ev.BannerImageUrl;
        ev.BannerImageUrl = newUrl;
        await _db.SaveChangesAsync(ct);
        await _blobs.TryDeleteAsync(oldUrl, _logger);

        return Ok(ToResponse(ev));
    }

    private static void Apply(Event ev, EventRequest r)
    {
        ev.Name = r.Name.Trim();
        ev.EventDate = r.EventDate!.Value;
        ev.Location = r.Location.Trim();
        ev.Description = r.Description;
        ev.DistanceKm = r.DistanceKm!.Value;
        ev.EventType = r.EventType!.Value;
    }

    private static EventResponse ToResponse(Event e) => new()
    {
        EventId = e.EventID,
        OrganiserId = e.OrganiserID,
        OrganiserName = e.Organiser?.Name ?? string.Empty,
        Name = e.Name,
        EventDate = e.EventDate,
        Location = e.Location,
        Description = e.Description,
        DistanceKm = e.DistanceKm,
        EventType = e.EventType,
        CategoryCount = e.Categories.Count,
        EnrolmentCount = e.Categories.Sum(c => c.Enrolments.Count(en => en.Status == EnrolmentStatus.Registered)),
        BannerImageUrl = e.BannerImageUrl
    };

    // Organiser, categories and their enrolments - needed for CategoryCount and EnrolmentCount
    private IQueryable<Event> WithDetails() =>
        _db.Events
           .Include(e => e.Organiser)
           .Include(e => e.Categories).ThenInclude(c => c.Enrolments)
           .AsSplitQuery();
}
