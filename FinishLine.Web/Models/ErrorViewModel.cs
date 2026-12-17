namespace FinishLine.Web.Models;

/// <summary>Friendly error page content - never includes exception details or stack traces.</summary>
public class ErrorViewModel
{
    public int StatusCode { get; set; } = 500;
    public string Title { get; set; } = "Something went wrong";
    public string Message { get; set; } = "An unexpected error occurred. Please try again.";

    /// <summary>Shown so a problem can be traced in the logs.</summary>
    public string? RequestId { get; set; }
}
