using System.Net;

namespace FinishLine.Web.Services;

/// <summary>
/// The outcome of an API call: success, or the status code with a friendly message and any
/// field validation errors. Controllers never see raw HTTP responses or exceptions.
/// </summary>
public class ApiResult
{
    public bool Success { get; init; }
    public HttpStatusCode StatusCode { get; init; }

    /// <summary>A message that is safe to show to the user (never a stack trace).</summary>
    public string? ErrorMessage { get; init; }

    /// <summary>Field errors from a 400 response, keyed by the API's field name.</summary>
    public IReadOnlyDictionary<string, string[]> ValidationErrors { get; init; } = new Dictionary<string, string[]>();

    /// <summary>400 or 409 - the user can fix the input and try again.</summary>
    public bool IsUserError => StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict;

    public static ApiResult Ok(HttpStatusCode status = HttpStatusCode.OK) => new() { Success = true, StatusCode = status };

    public static ApiResult Fail(HttpStatusCode status, string message, IReadOnlyDictionary<string, string[]>? errors = null) =>
        new() { Success = false, StatusCode = status, ErrorMessage = message, ValidationErrors = errors ?? new Dictionary<string, string[]>() };
}

/// <summary>An API result that carries data on success.</summary>
public class ApiResult<T> : ApiResult
{
    public T? Data { get; init; }

    public static ApiResult<T> Ok(T data, HttpStatusCode status = HttpStatusCode.OK) =>
        new() { Success = true, StatusCode = status, Data = data };

    public static ApiResult<T> From(ApiResult failure) => new()
    {
        Success = false,
        StatusCode = failure.StatusCode,
        ErrorMessage = failure.ErrorMessage,
        ValidationErrors = failure.ValidationErrors
    };
}
