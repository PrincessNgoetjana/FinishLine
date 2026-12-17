using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FinishLine.API.Auth;
using FinishLine.API.Data;
using FinishLine.API.Dtos;
using FinishLine.API.Models;
using FinishLine.API.Services;

namespace FinishLine.API.Controllers;

/// <summary>Register, log in and log out.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : FinishLineControllerBase
{
    private readonly FinishLineContext _db;

    public AuthController(FinishLineContext db)
    {
        _db = db;
    }

    /// <summary>Registers a new account as an Organiser or a Participant.</summary>
    /// <remarks>
    /// The role decides which table the user is saved in (Organisers or Participants).
    /// An email can only be used once across both roles. The password is hashed before it is stored.
    /// </remarks>
    /// <response code="201">Account created.</response>
    /// <response code="400">Missing or invalid details.</response>
    /// <response code="409">The email is already registered.</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        // Same rule as PUT /api/users/me, so a future date of birth can't be saved at registration either
        if (request.DateOfBirth.HasValue && request.DateOfBirth.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { message = "Date of birth cannot be in the future." });

        var email = request.Email.Trim().ToLowerInvariant();

        bool emailTaken = await _db.Organisers.AnyAsync(o => o.Email == email)
                       || await _db.Participants.AnyAsync(p => p.Email == email);
        if (emailTaken)
            return Conflict(new { message = "An account with this email already exists." });

        var passwordHash = PasswordHelper.Hash(request.Password);
        AuthResponse response;

        if (request.Role == UserRole.Organiser)
        {
            var organiser = new Organiser
            {
                Name = request.Name.Trim(),
                Email = email,
                PasswordHash = passwordHash,
                Phone = request.Phone
            };
            _db.Organisers.Add(organiser);
            await _db.SaveChangesAsync();
            response = new AuthResponse { UserId = organiser.OrganiserID, Name = organiser.Name, Email = email, Role = UserRole.Organiser };
        }
        else
        {
            var participant = new Participant
            {
                Name = request.Name.Trim(),
                Email = email,
                PasswordHash = passwordHash,
                DateOfBirth = request.DateOfBirth
            };
            _db.Participants.Add(participant);
            await _db.SaveChangesAsync();
            response = new AuthResponse { UserId = participant.ParticipantID, Name = participant.Name, Email = email, Role = UserRole.Participant };
        }

        return Created("/api/users/me", response);
    }

    /// <summary>Logs in and starts a session.</summary>
    /// <remarks>
    /// On success the user's ID and role are stored in the session (cookie ".FinishLine.Session"),
    /// which keeps them logged in for all following requests.
    /// Seeded test users all use the password <c>Password123!</c>.
    /// </remarks>
    /// <response code="200">Logged in.</response>
    /// <response code="400">Missing email or password.</response>
    /// <response code="401">Wrong email or password.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        AuthResponse? user = null;

        var organiser = await _db.Organisers.FirstOrDefaultAsync(o => o.Email == email);
        if (organiser != null && PasswordHelper.Verify(organiser.PasswordHash, request.Password))
        {
            user = new AuthResponse { UserId = organiser.OrganiserID, Name = organiser.Name, Email = organiser.Email, Role = UserRole.Organiser, ProfilePictureUrl = organiser.ProfilePictureUrl };
        }
        else
        {
            var participant = await _db.Participants.FirstOrDefaultAsync(p => p.Email == email);
            if (participant != null && PasswordHelper.Verify(participant.PasswordHash, request.Password))
                user = new AuthResponse { UserId = participant.ParticipantID, Name = participant.Name, Email = participant.Email, Role = UserRole.Participant, ProfilePictureUrl = participant.ProfilePictureUrl };
        }

        if (user == null)
            return Unauthorized(new { message = "Invalid email or password." });

        HttpContext.Session.Clear();
        HttpContext.Session.SetInt32(SessionKeys.UserId, user.UserId);
        HttpContext.Session.SetString(SessionKeys.Role, user.Role.ToString());
        HttpContext.Session.SetString(SessionKeys.Name, user.Name);

        return Ok(user);
    }

    /// <summary>Logs out and ends the session.</summary>
    /// <response code="204">Logged out.</response>
    /// <response code="401">Not logged in.</response>
    [HttpPost("logout")]
    [SessionAuthorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return NoContent();
    }
}
