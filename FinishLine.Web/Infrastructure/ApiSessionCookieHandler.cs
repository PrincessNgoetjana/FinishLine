using System.Net.Http.Headers;

namespace FinishLine.Web.Infrastructure;

/// <summary>
/// Forwards the logged-in user's API session cookie on every call to the FinishLine API.
///
/// The API keeps users logged in with the ".FinishLine.Session" cookie. The browser never sees that
/// cookie: after login the MVC app stores its value in the MVC session, and this handler adds it to
/// each outgoing request and saves any new value the API sends back. The primary handler has
/// UseCookies = false, so the shared HttpClient never mixes up cookies between users.
/// </summary>
public class ApiSessionCookieHandler : DelegatingHandler
{
    public const string ApiCookieName = ".FinishLine.Session";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public ApiSessionCookieHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var session = _httpContextAccessor.HttpContext?.Session;

        var apiCookie = session?.GetString(SessionKeys.ApiCookie);
        if (!string.IsNullOrEmpty(apiCookie))
            request.Headers.Add("Cookie", $"{ApiCookieName}={apiCookie}");

        var response = await base.SendAsync(request, cancellationToken);

        // Login (or a refreshed session) returns a new cookie value - remember it for later calls
        var newValue = ReadApiCookie(response.Headers);
        if (session != null && newValue != null)
            session.SetString(SessionKeys.ApiCookie, newValue);

        return response;
    }

    private static string? ReadApiCookie(HttpResponseHeaders headers)
    {
        if (!headers.TryGetValues("Set-Cookie", out var setCookies)) return null;

        foreach (var header in setCookies)
        {
            if (!header.StartsWith(ApiCookieName + "=", StringComparison.Ordinal)) continue;
            var value = header[(ApiCookieName.Length + 1)..].Split(';')[0];
            return string.IsNullOrEmpty(value) ? null : value;
        }
        return null;
    }
}
