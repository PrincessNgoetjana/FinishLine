using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FinishLine.API.Auth;
using FinishLine.API.Data;
using FinishLine.API.Dtos;
using FinishLine.API.Models;

namespace FinishLine.API.Controllers;

/// <summary>Age or distance categories within an event. Anyone can view; only the event's organiser can manage them.</summary>
[ApiController]
[Route("api/events/{eventId:int}/categories")]
[Produces("application/json")]
public class CategoriesController : FinishLineControllerBase
{
    private readonly FinishLineContext _db;

    public CategoriesController(FinishLineContext db)
    {
        _db = db;
    }

    /// <summary>Lists all categories for an event.</summary>
    /// <response code="200">The event's categories.</response>
    /// <response code="404">No event with this ID.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CategoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAll(int eventId)
    {
        if (!await _db.Events.AnyAsync(e => e.EventID == eventId))
            return NotFound(new { message = "Event not found." });

        var categories = await _db.Categories.Include(c => c.Enrolments)
            .Where(c => c.EventID == eventId)
            .OrderBy(c => c.DistanceKm).ThenBy(c => c.Name)
            .ToListAsync();
        return Ok(categories.Select(ToResponse));
    }

    /// <summary>Gets one category of an event.</summary>
    /// <response code="200">The category.</response>
    /// <response code="404">No such category in this event.</response>
    [HttpGet("{categoryId:int}")]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int eventId, int categoryId)
    {
        var category = await _db.Categories.Include(c => c.Enrolments)
            .FirstOrDefaultAsync(c => c.CategoryID == categoryId && c.EventID == eventId);
        return category == null ? NotFound(new { message = "Category not found for this event." }) : Ok(ToResponse(category));
    }

    /// <summary>Adds a category to one of the logged-in organiser's events.</summary>
    /// <response code="201">Category created.</response>
    /// <response code="400">Invalid details.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Participant, or the event belongs to another organiser.</response>
    /// <response code="404">No event with this ID.</response>
    [HttpPost]
    [SessionAuthorize(UserRole.Organiser)]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(int eventId, [FromBody] CategoryRequest request)
    {
        var ev = await _db.Events.FindAsync(eventId);
        if (ev == null) return NotFound(new { message = "Event not found." });
        if (ev.OrganiserID != CurrentUserId) return Forbidden("You can only add categories to your own events.");

        var category = new Category
        {
            EventID = eventId,
            Name = request.Name.Trim(),
            DistanceKm = request.DistanceKm!.Value,
            MaxParticipants = request.MaxParticipants!.Value
        };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { eventId, categoryId = category.CategoryID }, ToResponse(category));
    }

    /// <summary>Updates a category in one of the logged-in organiser's events.</summary>
    /// <remarks>MaxParticipants cannot be lowered below the number of people already enrolled.</remarks>
    /// <response code="200">Updated category.</response>
    /// <response code="400">Invalid details.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Participant, or the event belongs to another organiser.</response>
    /// <response code="404">No such category in this event.</response>
    [HttpPut("{categoryId:int}")]
    [SessionAuthorize(UserRole.Organiser)]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int eventId, int categoryId, [FromBody] CategoryRequest request)
    {
        var category = await _db.Categories.Include(c => c.Event).Include(c => c.Enrolments)
            .FirstOrDefaultAsync(c => c.CategoryID == categoryId && c.EventID == eventId);
        if (category == null) return NotFound(new { message = "Category not found for this event." });
        if (category.Event!.OrganiserID != CurrentUserId) return Forbidden("You can only update categories in your own events.");

        int enrolled = category.Enrolments.Count(e => e.Status == EnrolmentStatus.Registered);
        if (request.MaxParticipants!.Value < enrolled)
            return BadRequest(new { message = $"MaxParticipants cannot be lower than the {enrolled} people already enrolled." });

        category.Name = request.Name.Trim();
        category.DistanceKm = request.DistanceKm!.Value;
        category.MaxParticipants = request.MaxParticipants.Value;
        await _db.SaveChangesAsync();
        return Ok(ToResponse(category));
    }

    /// <summary>Deletes a category from one of the logged-in organiser's events.</summary>
    /// <remarks>Also deletes the category's enrolments and results.</remarks>
    /// <response code="204">Category deleted.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Participant, or the event belongs to another organiser.</response>
    /// <response code="404">No such category in this event.</response>
    [HttpDelete("{categoryId:int}")]
    [SessionAuthorize(UserRole.Organiser)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int eventId, int categoryId)
    {
        var category = await _db.Categories.Include(c => c.Event)
            .FirstOrDefaultAsync(c => c.CategoryID == categoryId && c.EventID == eventId);
        if (category == null) return NotFound(new { message = "Category not found for this event." });
        if (category.Event!.OrganiserID != CurrentUserId) return Forbidden("You can only delete categories in your own events.");

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static CategoryResponse ToResponse(Category c)
    {
        int enrolled = c.Enrolments.Count(e => e.Status == EnrolmentStatus.Registered);
        return new CategoryResponse
        {
            CategoryId = c.CategoryID,
            EventId = c.EventID,
            Name = c.Name,
            DistanceKm = c.DistanceKm,
            MaxParticipants = c.MaxParticipants,
            EnrolledCount = enrolled,
            SpotsLeft = Math.Max(0, c.MaxParticipants - enrolled)
        };
    }
}
