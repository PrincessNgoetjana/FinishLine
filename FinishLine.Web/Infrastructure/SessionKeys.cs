namespace FinishLine.Web.Infrastructure;

/// <summary>Keys for the values the MVC app keeps in its own session.</summary>
public static class SessionKeys
{
    /// <summary>Value of the API's ".FinishLine.Session" cookie, forwarded on every API call.</summary>
    public const string ApiCookie = "ApiSessionCookie";

    public const string UserId = "UserId";
    public const string Role = "Role";
    public const string Name = "Name";
    public const string Email = "Email";

    /// <summary>Blob URL of the user's profile picture (for the navbar avatar).</summary>
    public const string Avatar = "Avatar";
}
