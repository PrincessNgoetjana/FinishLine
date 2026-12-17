using FinishLine.Web.Models.Api;

namespace FinishLine.Web.Infrastructure;

/// <summary>
/// Reads and writes the logged-in user in the MVC session. The API decides who the user is
/// (login/register); the MVC app only remembers the answer so it can show the right navbar
/// and redirect pages for the wrong role before calling the API.
/// </summary>
public static class UserSession
{
    /// <summary>Saves the user returned by the API's login. Keeps the API session cookie that was just stored.</summary>
    public static void SignIn(this ISession session, AuthResponse user)
    {
        session.SetInt32(SessionKeys.UserId, user.UserId);
        session.SetString(SessionKeys.Name, user.Name);
        session.SetString(SessionKeys.Email, user.Email);
        session.SetString(SessionKeys.Role, user.Role.ToString());
        SetAvatar(session, user.ProfilePictureUrl);
    }

    /// <summary>Updates the cached name and picture after the profile changes.</summary>
    public static void UpdateProfile(this ISession session, string name, string? profilePictureUrl)
    {
        session.SetString(SessionKeys.Name, name);
        SetAvatar(session, profilePictureUrl);
    }

    /// <summary>Forgets the user and the API session cookie.</summary>
    public static void SignOut(this ISession session) => session.Clear();

    public static bool IsLoggedIn(this ISession session) =>
        session.GetInt32(SessionKeys.UserId) != null && session.GetRole() != null;

    public static int? GetUserId(this ISession session) => session.GetInt32(SessionKeys.UserId);

    public static string? GetUserName(this ISession session) => session.GetString(SessionKeys.Name);

    public static string? GetAvatar(this ISession session) => session.GetString(SessionKeys.Avatar);

    /// <summary>The logged-in user's role, or null for a guest.</summary>
    public static UserRole? GetRole(this ISession session) =>
        Enum.TryParse<UserRole>(session.GetString(SessionKeys.Role), out var role) ? role : null;

    private static void SetAvatar(ISession session, string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) session.Remove(SessionKeys.Avatar);
        else session.SetString(SessionKeys.Avatar, url);
    }
}
