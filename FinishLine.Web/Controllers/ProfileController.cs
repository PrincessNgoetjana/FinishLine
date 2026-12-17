using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Infrastructure;
using FinishLine.Web.Models;
using FinishLine.Web.Models.Api;
using FinishLine.Web.Services;

namespace FinishLine.Web.Controllers;

/// <summary>The logged-in user's profile (Organisers and Participants).</summary>
[RequireRole]
public class ProfileController : FinishLineControllerBase
{
    private readonly FinishLineApiClient _api;

    public ProfileController(FinishLineApiClient api)
    {
        _api = api;
    }

    /// <summary>Shows the profile (GET /api/users/me).</summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await _api.GetMyProfileAsync(ct);
        if (!result.Success) return ApiFailure(result);

        // Keep the navbar in step with the API (e.g. a picture changed from another browser)
        HttpContext.Session.UpdateProfile(result.Data!.Name, result.Data.ProfilePictureUrl);
        return View(ToViewModel(result.Data));
    }

    /// <summary>
    /// Saves the name plus the phone (Organisers) or date of birth (Participants) (PUT /api/users/me).
    /// Email and role cannot be changed.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ProfileViewModel model, CancellationToken ct)
    {
        // Email and role are read-only (not posted), and only the field for the user's own role is on the form
        ModelState.Remove(nameof(model.Email));
        ModelState.Remove(nameof(model.Role));
        var role = CurrentRole;
        if (role == UserRole.Organiser) ModelState.Remove(nameof(model.DateOfBirth));
        else ModelState.Remove(nameof(model.Phone));

        if (!ModelState.IsValid) return await RedisplayAsync(model, ct);

        var request = new UpdateProfileRequest
        {
            Name = model.Name.Trim(),
            Phone = role == UserRole.Organiser && !string.IsNullOrWhiteSpace(model.Phone) ? model.Phone.Trim() : null,
            DateOfBirth = role == UserRole.Participant ? model.DateOfBirth : null
        };

        var result = await _api.UpdateMyProfileAsync(request, ct);
        if (result.StatusCode is System.Net.HttpStatusCode.BadRequest)
        {
            AddApiErrors(result, model);
            return await RedisplayAsync(model, ct);
        }
        if (!result.Success) return ApiFailure(result, RedirectToAction(nameof(Index)));

        HttpContext.Session.UpdateProfile(result.Data!.Name, result.Data.ProfilePictureUrl);
        FlashSuccess("Your profile has been updated.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Profile picture ----------

    /// <summary>
    /// Uploads a new profile picture (POST /api/users/me/picture): MVC -> API -> Azure Blob Storage.
    /// The API checks the file type (JPG, PNG or WebP) and size (5 MB).
    /// </summary>
    /// <param name="file">The image chosen on the form.</param>
    /// <param name="ct">Cancelled if the user leaves the page.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> Picture(IFormFile? file, CancellationToken ct)
    {
        if (file == null || file.Length == 0)
        {
            FlashError("Please choose an image to upload.");
            return RedirectToAction(nameof(Index));
        }

        // Wrong type, too large or Blob Storage down: the API's message is shown as an alert
        var result = await _api.UploadProfilePictureAsync(file, ct);
        if (!result.Success)
        {
            if (result.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
            {
                FlashError(result.ErrorMessage ?? "Image storage is not available right now. Please try again later.");
                return RedirectToAction(nameof(Index));
            }
            return ApiFailure(result, RedirectToAction(nameof(Index)));
        }

        HttpContext.Session.UpdateProfile(result.Data!.Name, result.Data.ProfilePictureUrl);
        FlashSuccess("Your profile picture has been updated.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Helpers ----------

    /// <summary>Shows the form again with the user's input, reloading the read-only fields from the API.</summary>
    private async Task<IActionResult> RedisplayAsync(ProfileViewModel model, CancellationToken ct)
    {
        var current = await _api.GetMyProfileAsync(ct);
        if (!current.Success) return ApiFailure(current);

        model.Email = current.Data!.Email;
        model.Role = current.Data.Role;
        model.ProfilePictureUrl = current.Data.ProfilePictureUrl;
        return View(nameof(Index), model);
    }

    private static ProfileViewModel ToViewModel(ProfileResponse profile) => new()
    {
        Email = profile.Email,
        Role = profile.Role,
        ProfilePictureUrl = profile.ProfilePictureUrl,
        Name = profile.Name,
        Phone = profile.Phone,
        DateOfBirth = profile.DateOfBirth
    };
}
