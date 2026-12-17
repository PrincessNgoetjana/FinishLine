using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using FinishLine.Web.Models;

namespace FinishLine.Web.Controllers;

/// <summary>Friendly error pages for unhandled exceptions, status codes (404 etc.) and access denied.</summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class ErrorController : Controller
{
    private readonly ILogger<ErrorController> _logger;

    public ErrorController(ILogger<ErrorController> logger)
    {
        _logger = logger;
    }

    /// <summary>Unhandled exceptions (UseExceptionHandler). The details are logged, never shown.</summary>
    [Route("Error")]
    public IActionResult Index()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (feature?.Error != null)
            _logger.LogError(feature.Error, "Unhandled exception on {Path}", feature.Path);

        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View("Error", new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
    }

    /// <summary>Status code pages (UseStatusCodePagesWithReExecute), e.g. /Error/404.</summary>
    [Route("Error/{statusCode:int}")]
    public IActionResult Status(int statusCode)
    {
        if (statusCode == StatusCodes.Status403Forbidden) return AccessDenied();

        var model = statusCode switch
        {
            404 => new ErrorViewModel { Title = "Page not found", Message = "We couldn't find that page or record. It may have been moved or deleted." },
            400 => new ErrorViewModel { Title = "Invalid request", Message = "The link or form was not valid. Please go back and try again." },
            _ => new ErrorViewModel()
        };
        model.StatusCode = statusCode;
        model.RequestId = HttpContext.TraceIdentifier;
        return View("Error", model);
    }

    /// <summary>Shown when a logged-in user opens a page for another role.</summary>
    [Route("Error/AccessDenied")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("AccessDenied");
    }
}
