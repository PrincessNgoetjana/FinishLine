using Microsoft.AspNetCore.Mvc;
using FinishLine.API.Auth;
using FinishLine.API.Data;
using FinishLine.API.Dtos;
using FinishLine.API.Models;
using FinishLine.API.Services;

namespace FinishLine.API.Controllers;

/// <summary>View and update the logged-in user's own profile (Organisers and Participants).</summary>
[ApiController]
[Route("api/users")]
[Produces("application/json")]
[SessionAuthorize]
public class UsersController : FinishLineControllerBase
{
    private readonly FinishLineContext _db;
    private readonly IBlobStorageService _blobs;
    private readonly ILogger<UsersController> _logger;

    public UsersController(FinishLineContext db, IBlobStorageService blobs, ILogger<UsersController> logger)
    {
        _db = db;
        _blobs = blobs;
        _logger = logger;
    }

    /// <summary>Gets the logged-in user's own profile.</summary>
    /// <response code="200">The profile.</response>
    /// <response code="401">Not logged in.</response>
    [HttpGet("me")]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMe()
    {
        var profile = await LoadProfileAsync();
        return profile == null ? NotFound(new { message = "User not found." }) : Ok(profile);
    }

    /// <summary>Updates the logged-in user's own profile.</summary>
    /// <remarks>Organisers can change Name and Phone. Participants can change Name and DateOfBirth.</remarks>
    /// <response code="200">Updated profile.</response>
    /// <response code="400">Invalid details.</response>
    /// <response code="401">Not logged in.</response>
    [HttpPut("me")]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileRequest request)
    {
        if (request.DateOfBirth.HasValue && request.DateOfBirth.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { message = "Date of birth cannot be in the future." });

        if (CurrentRole == UserRole.Organiser)
        {
            var organiser = await _db.Organisers.FindAsync(CurrentUserId);
            if (organiser == null) return NotFound(new { message = "User not found." });
            organiser.Name = request.Name.Trim();
            organiser.Phone = request.Phone;
        }
        else
        {
            var participant = await _db.Participants.FindAsync(CurrentUserId);
            if (participant == null) return NotFound(new { message = "User not found." });
            participant.Name = request.Name.Trim();
            participant.DateOfBirth = request.DateOfBirth;
        }

        await _db.SaveChangesAsync();
        HttpContext.Session.SetString(SessionKeys.Name, request.Name.Trim());
        return Ok(await LoadProfileAsync());
    }

    /// <summary>Uploads or replaces the logged-in user's profile picture.</summary>
    /// <remarks>
    /// Send the image as multipart/form-data in a field called <c>file</c>. JPG, PNG or WebP, at most 5 MB.
    /// The image is stored in Azure Blob Storage; any previous picture is deleted.
    /// </remarks>
    /// <param name="file">The profile picture.</param>
    /// <param name="ct">Cancelled if the client disconnects.</param>
    /// <response code="200">Picture saved; returns the updated profile with its ProfilePictureUrl.</response>
    /// <response code="400">No file, wrong file type, or larger than 5 MB.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="503">Image storage is unavailable.</response>
    [HttpPost("me/picture")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> UploadPicture(IFormFile? file, CancellationToken ct)
    {
        var error = ImageUploadRules.Validate(file, out var extension, out var contentType);
        if (error != null) return BadRequest(new { message = error });

        Organiser? organiser = null;
        Participant? participant = null;
        if (CurrentRole == UserRole.Organiser) organiser = await _db.Organisers.FindAsync([CurrentUserId], ct);
        else participant = await _db.Participants.FindAsync([CurrentUserId], ct);
        if (organiser == null && participant == null) return NotFound(new { message = "User not found." });

        string newUrl;
        try
        {
            await using var stream = file!.OpenReadStream();
            newUrl = await _blobs.UploadAsync(stream, "profile", extension, contentType, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Profile picture upload failed for user {UserId}", CurrentUserId);
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "Image storage is unavailable right now. Please try again later." });
        }

        string? oldUrl;
        if (organiser != null) { oldUrl = organiser.ProfilePictureUrl; organiser.ProfilePictureUrl = newUrl; }
        else { oldUrl = participant!.ProfilePictureUrl; participant.ProfilePictureUrl = newUrl; }

        await _db.SaveChangesAsync(ct);
        await _blobs.TryDeleteAsync(oldUrl, _logger);
        return Ok(await LoadProfileAsync());
    }

    private async Task<ProfileResponse?> LoadProfileAsync()
    {
        if (CurrentRole == UserRole.Organiser)
        {
            var o = await _db.Organisers.FindAsync(CurrentUserId);
            return o == null ? null : new ProfileResponse
            {
                UserId = o.OrganiserID, Name = o.Name, Email = o.Email, Role = UserRole.Organiser, Phone = o.Phone,
                ProfilePictureUrl = o.ProfilePictureUrl
            };
        }

        var p = await _db.Participants.FindAsync(CurrentUserId);
        return p == null ? null : new ProfileResponse
        {
            UserId = p.ParticipantID, Name = p.Name, Email = p.Email, Role = UserRole.Participant, DateOfBirth = p.DateOfBirth,
            ProfilePictureUrl = p.ProfilePictureUrl
        };
    }
}
