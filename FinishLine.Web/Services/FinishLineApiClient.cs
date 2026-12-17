using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.WebUtilities;
using FinishLine.Web.Models.Api;

namespace FinishLine.Web.Services;

/// <summary>
/// Typed HttpClient for the FinishLine API - the MVC app's only source of data.
/// Created by IHttpClientFactory with the API base address and the session cookie handler.
/// Every call returns an <see cref="ApiResult"/>, so network failures and error responses
/// are turned into friendly messages instead of exceptions.
/// </summary>
public class FinishLineApiClient
{
    /// <summary>
    /// Same JSON rules as the API: camelCase names and enums as text (e.g. "Organiser").
    /// </summary>
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private const string UnavailableMessage = "The FinishLine service is currently unavailable. Please try again in a moment.";

    private readonly HttpClient _http;
    private readonly ILogger<FinishLineApiClient> _logger;

    public FinishLineApiClient(HttpClient http, ILogger<FinishLineApiClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    #region Auth

    /// <summary>Creates a new Organiser or Participant account and logs it in (POST /api/auth/register).</summary>
    /// <returns>201 with the new user; 400 for invalid details; 409 if the email is already registered.</returns>
    public Task<ApiResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default) =>
        PostJsonAsync<AuthResponse>("api/auth/register", request, ct);

    /// <summary>Logs in with email and password (POST /api/auth/login). The API session cookie is kept by the cookie handler.</summary>
    /// <returns>200 with the user; 400 for missing fields; 401 for a wrong email or password.</returns>
    public Task<ApiResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default) =>
        PostJsonAsync<AuthResponse>("api/auth/login", request, ct);

    /// <summary>Ends the API session (POST /api/auth/logout).</summary>
    /// <returns>204 when logged out; 401 if the session had already expired.</returns>
    public Task<ApiResult> LogoutAsync(CancellationToken ct = default) =>
        PostAsync("api/auth/logout", ct);

    #endregion

    #region Users

    /// <summary>Gets the logged-in user's profile (GET /api/users/me).</summary>
    /// <returns>200 with the profile; 401 if not logged in.</returns>
    public Task<ApiResult<ProfileResponse>> GetMyProfileAsync(CancellationToken ct = default) =>
        GetAsync<ProfileResponse>("api/users/me", ct);

    /// <summary>Updates the logged-in user's name, phone (Organisers) or date of birth (Participants) (PUT /api/users/me).</summary>
    /// <returns>200 with the updated profile; 400 for invalid details; 401 if not logged in.</returns>
    public Task<ApiResult<ProfileResponse>> UpdateMyProfileAsync(UpdateProfileRequest request, CancellationToken ct = default) =>
        PutJsonAsync<ProfileResponse>("api/users/me", request, ct);

    /// <summary>Uploads or replaces the profile picture (POST /api/users/me/picture). MVC -> API -> Blob Storage.</summary>
    /// <returns>200 with the updated profile; 400 for a wrong file type or size; 503 if image storage is down.</returns>
    public Task<ApiResult<ProfileResponse>> UploadProfilePictureAsync(IFormFile file, CancellationToken ct = default) =>
        PostFileAsync<ProfileResponse>("api/users/me/picture", file, ct);

    #endregion

    #region Events

    /// <summary>Lists events, optionally filtered by location, type and date range (GET /api/events). Anyone may call this.</summary>
    /// <param name="location">Part of the location, e.g. "Soweto".</param>
    /// <param name="eventType">Run, Walk or Cycle.</param>
    /// <param name="fromDate">Only events on or after this date.</param>
    /// <param name="toDate">Only events on or before this date.</param>
    /// <param name="ct">Cancelled if the user's request is aborted.</param>
    public Task<ApiResult<List<EventResponse>>> GetEventsAsync(string? location = null, EventType? eventType = null,
        DateOnly? fromDate = null, DateOnly? toDate = null, CancellationToken ct = default)
    {
        var query = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(location)) query["location"] = location.Trim();
        if (eventType.HasValue) query["eventType"] = eventType.Value.ToString();
        if (fromDate.HasValue) query["fromDate"] = fromDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (toDate.HasValue) query["toDate"] = toDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return GetAsync<List<EventResponse>>(QueryHelpers.AddQueryString("api/events", query), ct);
    }

    /// <summary>Gets one event (GET /api/events/{id}).</summary>
    /// <returns>200 with the event; 404 if it does not exist.</returns>
    public Task<ApiResult<EventResponse>> GetEventAsync(int id, CancellationToken ct = default) =>
        GetAsync<EventResponse>($"api/events/{id}", ct);

    /// <summary>Lists the logged-in organiser's own events (GET /api/events/mine).</summary>
    /// <returns>200 with the events; 401 if not logged in; 403 for Participants.</returns>
    public Task<ApiResult<List<EventResponse>>> GetMyEventsAsync(CancellationToken ct = default) =>
        GetAsync<List<EventResponse>>("api/events/mine", ct);

    /// <summary>Creates an event owned by the logged-in organiser (POST /api/events).</summary>
    /// <returns>201 with the new event; 400 for invalid details; 401/403 if not an organiser.</returns>
    public Task<ApiResult<EventResponse>> CreateEventAsync(EventRequest request, CancellationToken ct = default) =>
        PostJsonAsync<EventResponse>("api/events", request, ct);

    /// <summary>Updates one of the organiser's events (PUT /api/events/{id}).</summary>
    /// <returns>200 with the updated event; 400 for invalid details; 403 if not the owner; 404 if it does not exist.</returns>
    public Task<ApiResult<EventResponse>> UpdateEventAsync(int id, EventRequest request, CancellationToken ct = default) =>
        PutJsonAsync<EventResponse>($"api/events/{id}", request, ct);

    /// <summary>Deletes one of the organiser's events with its categories and enrolments (DELETE /api/events/{id}).</summary>
    /// <returns>204 when deleted; 403 if not the owner; 404 if it does not exist.</returns>
    public Task<ApiResult> DeleteEventAsync(int id, CancellationToken ct = default) =>
        DeleteAsync($"api/events/{id}", ct);

    /// <summary>Uploads or replaces an event's banner image (POST /api/events/{id}/banner). MVC -> API -> Blob Storage.</summary>
    /// <returns>200 with the updated event; 400 for a wrong file type or size; 403/404; 503 if image storage is down.</returns>
    public Task<ApiResult<EventResponse>> UploadEventBannerAsync(int id, IFormFile file, CancellationToken ct = default) =>
        PostFileAsync<EventResponse>($"api/events/{id}/banner", file, ct);

    #endregion

    #region Categories

    /// <summary>Lists an event's categories with enrolled counts and spots left (GET /api/events/{eventId}/categories).</summary>
    /// <returns>200 with the categories; 404 if the event does not exist.</returns>
    public Task<ApiResult<List<CategoryResponse>>> GetCategoriesAsync(int eventId, CancellationToken ct = default) =>
        GetAsync<List<CategoryResponse>>($"api/events/{eventId}/categories", ct);

    /// <summary>Gets one category of an event (GET /api/events/{eventId}/categories/{categoryId}).</summary>
    /// <returns>200 with the category; 404 if it is not part of the event.</returns>
    public Task<ApiResult<CategoryResponse>> GetCategoryAsync(int eventId, int categoryId, CancellationToken ct = default) =>
        GetAsync<CategoryResponse>($"api/events/{eventId}/categories/{categoryId}", ct);

    /// <summary>Adds a category to one of the organiser's events (POST /api/events/{eventId}/categories).</summary>
    /// <returns>201 with the new category; 400 for invalid details; 403 if not the owner; 404 if the event does not exist.</returns>
    public Task<ApiResult<CategoryResponse>> CreateCategoryAsync(int eventId, CategoryRequest request, CancellationToken ct = default) =>
        PostJsonAsync<CategoryResponse>($"api/events/{eventId}/categories", request, ct);

    /// <summary>Updates a category (PUT /api/events/{eventId}/categories/{categoryId}).</summary>
    /// <returns>200 with the updated category; 400 if invalid or MaxParticipants is below the enrolled count; 403; 404.</returns>
    public Task<ApiResult<CategoryResponse>> UpdateCategoryAsync(int eventId, int categoryId, CategoryRequest request, CancellationToken ct = default) =>
        PutJsonAsync<CategoryResponse>($"api/events/{eventId}/categories/{categoryId}", request, ct);

    /// <summary>Deletes a category and its enrolments (DELETE /api/events/{eventId}/categories/{categoryId}).</summary>
    /// <returns>204 when deleted; 403 if not the owner; 404 if it is not part of the event.</returns>
    public Task<ApiResult> DeleteCategoryAsync(int eventId, int categoryId, CancellationToken ct = default) =>
        DeleteAsync($"api/events/{eventId}/categories/{categoryId}", ct);

    #endregion

    #region Enrolments

    /// <summary>Enrols the logged-in participant in a category (POST /api/events/{eventId}/categories/{categoryId}/enrolments).</summary>
    /// <returns>201 with the enrolment; 403 for Organisers; 404 if the category is not found; 409 if already enrolled or full.</returns>
    public Task<ApiResult<EnrolmentResponse>> EnrolAsync(int eventId, int categoryId, CancellationToken ct = default) =>
        PostJsonAsync<EnrolmentResponse>($"api/events/{eventId}/categories/{categoryId}/enrolments", null, ct);

    /// <summary>Cancels one of the participant's enrolments (DELETE /api/enrolments/{enrolmentId}).</summary>
    /// <returns>204 when cancelled; 403 if it is someone else's; 404; 409 if a result has already been captured.</returns>
    public Task<ApiResult> CancelEnrolmentAsync(int enrolmentId, CancellationToken ct = default) =>
        DeleteAsync($"api/enrolments/{enrolmentId}", ct);

    /// <summary>Lists the logged-in participant's enrolments (GET /api/enrolments/me).</summary>
    /// <returns>200 with the enrolments; 401 if not logged in; 403 for Organisers.</returns>
    public Task<ApiResult<List<EnrolmentResponse>>> GetMyEnrolmentsAsync(CancellationToken ct = default) =>
        GetAsync<List<EnrolmentResponse>>("api/enrolments/me", ct);

    /// <summary>Lists everyone enrolled in one of the organiser's events (GET /api/events/{eventId}/enrolments).</summary>
    /// <returns>200 with the enrolments; 403 if not the owner; 404 if the event does not exist.</returns>
    public Task<ApiResult<List<EnrolmentResponse>>> GetEventEnrolmentsAsync(int eventId, CancellationToken ct = default) =>
        GetAsync<List<EnrolmentResponse>>($"api/events/{eventId}/enrolments", ct);

    #endregion

    #region Results

    /// <summary>Captures a result for an enrolment (POST /api/events/{eventId}/categories/{categoryId}/results).</summary>
    /// <returns>201 with the result; 400 if invalid or the event has not happened yet; 403; 404; 409 if it already exists or the position is taken.</returns>
    public Task<ApiResult<ResultResponse>> CaptureResultAsync(int eventId, int categoryId, CreateResultRequest request, CancellationToken ct = default) =>
        PostJsonAsync<ResultResponse>($"api/events/{eventId}/categories/{categoryId}/results", request, ct);

    /// <summary>Corrects a captured result (PUT /api/results/{resultId}).</summary>
    /// <returns>200 with the updated result; 400 if invalid; 403 if not the owner; 404; 409 if the position is taken.</returns>
    public Task<ApiResult<ResultResponse>> UpdateResultAsync(int resultId, UpdateResultRequest request, CancellationToken ct = default) =>
        PutJsonAsync<ResultResponse>($"api/results/{resultId}", request, ct);

    /// <summary>Gets a category's leaderboard, ordered by position (GET /api/events/{eventId}/categories/{categoryId}/results). Anyone may call this.</summary>
    /// <returns>200 with the results; 404 if the category is not part of the event.</returns>
    public Task<ApiResult<List<ResultResponse>>> GetCategoryResultsAsync(int eventId, int categoryId, CancellationToken ct = default) =>
        GetAsync<List<ResultResponse>>($"api/events/{eventId}/categories/{categoryId}/results", ct);

    /// <summary>Lists the logged-in participant's race history (GET /api/results/me).</summary>
    /// <returns>200 with the results; 401 if not logged in; 403 for Organisers.</returns>
    public Task<ApiResult<List<ResultResponse>>> GetMyResultsAsync(CancellationToken ct = default) =>
        GetAsync<List<ResultResponse>>("api/results/me", ct);

    #endregion

    #region Core HTTP helpers

    private Task<ApiResult<T>> GetAsync<T>(string url, CancellationToken ct) =>
        SendAsync<T>(new HttpRequestMessage(HttpMethod.Get, url), ct);

    private Task<ApiResult<T>> PostJsonAsync<T>(string url, object? body, CancellationToken ct) =>
        SendAsync<T>(new HttpRequestMessage(HttpMethod.Post, url) { Content = body == null ? null : JsonContent.Create(body, options: JsonOptions) }, ct);

    private Task<ApiResult<T>> PutJsonAsync<T>(string url, object body, CancellationToken ct) =>
        SendAsync<T>(new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(body, options: JsonOptions) }, ct);

    private Task<ApiResult> PostAsync(string url, CancellationToken ct) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Post, url), ct);

    private Task<ApiResult> DeleteAsync(string url, CancellationToken ct) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Delete, url), ct);

    /// <summary>Sends an uploaded file to the API as multipart/form-data (field "file"). MVC -> API -> Blob.</summary>
    private async Task<ApiResult<T>> PostFileAsync<T>(string url, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.TryParse(file.ContentType, out var type)
            ? type : new MediaTypeHeaderValue("application/octet-stream");

        var form = new MultipartFormDataContent { { fileContent, "file", Path.GetFileName(file.FileName) } };
        return await SendAsync<T>(new HttpRequestMessage(HttpMethod.Post, url) { Content = form }, ct);
    }

    /// <summary>Sends the request and reads a JSON body of type <typeparamref name="T"/> on success.</summary>
    private async Task<ApiResult<T>> SendAsync<T>(HttpRequestMessage request, CancellationToken ct)
    {
        var (response, failure) = await TrySendAsync(request, ct);
        if (failure != null) return ApiResult<T>.From(failure);

        using (response)
        {
            if (!response!.IsSuccessStatusCode)
                return ApiResult<T>.From(await ReadFailureAsync(response, ct));

            try
            {
                var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
                return ApiResult<T>.Ok(data!, response.StatusCode);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                _logger.LogError(ex, "Could not read the API response for {Method} {Url}", request.Method, request.RequestUri);
                return ApiResult<T>.From(ApiResult.Fail(HttpStatusCode.BadGateway,
                    "We received an unexpected response from the FinishLine service. Please try again."));
            }
            catch (Exception ex) when (IsNetworkFailure(ex, ct))
            {
                _logger.LogError(ex, "FinishLine API connection lost while reading {Method} {Url}", request.Method, request.RequestUri);
                return ApiResult<T>.From(ApiResult.Fail(HttpStatusCode.ServiceUnavailable, UnavailableMessage));
            }
        }
    }

    /// <summary>Sends a request that returns no body (e.g. 204 No Content).</summary>
    private async Task<ApiResult> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var (response, failure) = await TrySendAsync(request, ct);
        if (failure != null) return failure;

        using (response)
            return response!.IsSuccessStatusCode ? ApiResult.Ok(response.StatusCode) : await ReadFailureAsync(response, ct);
    }

    /// <summary>
    /// Sends the request. If the API is down or times out, returns a 503 result instead of throwing.
    /// Only a cancellation requested by the caller (the user closed the page) is allowed to throw.
    /// </summary>
    private async Task<(HttpResponseMessage?, ApiResult?)> TrySendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            return (await _http.SendAsync(request, ct), null);
        }
        catch (Exception ex) when (IsNetworkFailure(ex, ct))
        {
            _logger.LogError(ex, "FinishLine API unreachable: {Method} {Url}", request.Method, request.RequestUri);
            return (null, ApiResult.Fail(HttpStatusCode.ServiceUnavailable, UnavailableMessage));
        }
        finally
        {
            request.Dispose();
        }
    }

    // HttpClient throws HttpRequestException when the API cannot be reached and
    // TaskCanceledException when the 30 second timeout runs out.
    private static bool IsNetworkFailure(Exception ex, CancellationToken ct) =>
        ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested);

    /// <summary>
    /// Reads the API's error body - { "message": "..." } or a ValidationProblemDetails with "errors" -
    /// and turns it into a message that is safe to show to the user.
    /// </summary>
    private async Task<ApiResult> ReadFailureAsync(HttpResponseMessage response, CancellationToken ct)
    {
        string? message = null;
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            if (!string.IsNullOrWhiteSpace(body))
            {
                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (root.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                        message = m.GetString();

                    if (root.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var field in errs.EnumerateObject())
                        {
                            var fieldMessages = field.Value.ValueKind == JsonValueKind.Array
                                ? field.Value.EnumerateArray()
                                    .Where(e => e.ValueKind == JsonValueKind.String)
                                    .Select(e => FriendlyValidationMessage(e.GetString()!))
                                    .Where(s => s.Length > 0).ToArray()
                                : [];
                            errors[CleanFieldName(field.Name)] = fieldMessages;
                        }
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Not JSON (e.g. an HTML error page) - fall back to the default message for the status code
        }
        catch (Exception ex) when (IsNetworkFailure(ex, ct))
        {
            // Connection dropped while reading the error body - the status code is still known
        }

        // A validation problem has no "message", so list the field messages instead
        if (string.IsNullOrWhiteSpace(message) && errors.Count > 0)
        {
            var all = errors.Values.SelectMany(v => v).Distinct().ToList();
            message = all.Count > 0 ? string.Join(" ", all) : "Please check your details and try again.";
        }

        if (string.IsNullOrWhiteSpace(message))
            message = DefaultMessage(response.StatusCode);

        if ((int)response.StatusCode >= 500)
            _logger.LogWarning("FinishLine API returned {Status} for {Method} {Url}",
                (int)response.StatusCode, response.RequestMessage?.Method, response.RequestMessage?.RequestUri);

        return ApiResult.Fail(response.StatusCode, message, errors);
    }

    // "$.eventDate" (JSON errors) or "EventDate" -> "EventDate"
    private static string CleanFieldName(string name)
    {
        var cleaned = name.TrimStart('$', '.');
        return cleaned.Length == 0 ? string.Empty : char.ToUpperInvariant(cleaned[0]) + cleaned[1..];
    }

    // System.Text.Json errors ("The JSON value could not be converted to ... Path: $.eventDate") are not
    // meant for users - replace them with a plain message.
    private static string FriendlyValidationMessage(string message) =>
        message.StartsWith("The JSON value", StringComparison.Ordinal) || message.Contains("Path: $", StringComparison.Ordinal)
            ? "This value is not in the right format."
            : message.Trim();

    private static string DefaultMessage(HttpStatusCode status) => status switch
    {
        HttpStatusCode.BadRequest => "Some of the details are not valid. Please check and try again.",
        HttpStatusCode.Unauthorized => "Please log in to continue.",
        HttpStatusCode.Forbidden => "You don't have permission to do that.",
        HttpStatusCode.NotFound => "Not found - it may have been removed.",
        HttpStatusCode.Conflict => "That could not be saved because it conflicts with existing data.",
        HttpStatusCode.ServiceUnavailable or HttpStatusCode.BadGateway or HttpStatusCode.GatewayTimeout => UnavailableMessage,
        _ => "Something went wrong on our side. Please try again."
    };

    #endregion
}
