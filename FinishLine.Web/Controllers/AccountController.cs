using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Infrastructure;
using FinishLine.Web.Models;
using FinishLine.Web.Models.Api;
using FinishLine.Web.Services;

namespace FinishLine.Web.Controllers;

/// <summary>
/// Register, log in and log out. The API checks the credentials and starts its own session;
/// this controller only stores the returned user in the MVC session and redirects by role.
/// </summary>
public class AccountController : FinishLineControllerBase
{
    private readonly FinishLineApiClient _api;

    public AccountController(FinishLineApiClient api)
    {
        _api = api;
    }

    // ---------- Login ----------

    /// <summary>Shows the login form. Users who are already logged in go straight to their start page.</summary>
    /// <param name="returnUrl">Local page to return to after logging in.</param>
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (HttpContext.Session.IsLoggedIn())
            return RedirectAfterSignIn(CurrentRole, returnUrl);

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    /// <summary>Logs in through the API (POST /api/auth/login) and remembers the user in the MVC session.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        // Drop any old user and API cookie so the new login starts a clean API session
        HttpContext.Session.SignOut();

        var result = await _api.LoginAsync(new LoginRequest { Email = model.Email.Trim(), Password = model.Password }, ct);
        if (!result.Success)
        {
            AddApiErrors(result, model);
            return View(model);
        }

        HttpContext.Session.SignIn(result.Data!);
        FlashSuccess($"Welcome back, {result.Data!.Name}!");
        return RedirectAfterSignIn(result.Data.Role, model.ReturnUrl);
    }

    // ---------- Register ----------

    /// <summary>Shows the registration form.</summary>
    [HttpGet]
    public IActionResult Register()
    {
        if (HttpContext.Session.IsLoggedIn())
            return RedirectToRoleHome(CurrentRole);

        return View(new RegisterViewModel());
    }

    /// <summary>
    /// Creates the account through the API (POST /api/auth/register), then logs in with the same
    /// details because the API's register does not start a session.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken ct)
    {
        // Only send the field that belongs to the chosen role (the other one is hidden on the form)
        if (model.Role == UserRole.Organiser)
        {
            model.DateOfBirth = null;
            ModelState.Remove(nameof(model.DateOfBirth));
        }
        else
        {
            model.Phone = null;
            ModelState.Remove(nameof(model.Phone));
        }

        if (!ModelState.IsValid) return View(model);

        HttpContext.Session.SignOut();

        var request = new RegisterRequest
        {
            Name = model.Name.Trim(),
            Email = model.Email.Trim(),
            Password = model.Password,
            Role = model.Role,
            Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
            DateOfBirth = model.DateOfBirth
        };

        var registered = await _api.RegisterAsync(request, ct);
        if (!registered.Success)
        {
            AddApiErrors(registered, model);
            return View(model);
        }

        var login = await _api.LoginAsync(new LoginRequest { Email = request.Email, Password = request.Password }, ct);
        if (!login.Success)
        {
            // The account exists - the user can still log in by hand
            FlashInfo("Your account was created. Please log in.");
            return RedirectToAction(nameof(Login));
        }

        HttpContext.Session.SignIn(login.Data!);
        FlashSuccess($"Welcome to FinishLine, {login.Data!.Name}! Your account has been created.");
        return RedirectToRoleHome(login.Data.Role);
    }

    // ---------- Logout ----------

    /// <summary>Ends the API session (POST /api/auth/logout) and clears the MVC session.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        // The result is not checked: a 401 (API session already expired) or the API being down
        // must not stop the user logging out of the MVC app
        if (HttpContext.Session.IsLoggedIn())
            await _api.LogoutAsync(ct);

        HttpContext.Session.SignOut();
        FlashInfo("You have been logged out.");
        return RedirectToAction("Index", "Home");
    }

    // Only local return URLs are followed, so the login page cannot be used to send users to another site
    private IActionResult RedirectAfterSignIn(UserRole? role, string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToRoleHome(role);
}
