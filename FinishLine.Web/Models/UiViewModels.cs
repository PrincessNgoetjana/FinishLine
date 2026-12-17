namespace FinishLine.Web.Models;

/// <summary>
/// The header at the top of every page (_PageHeader partial): title, subtitle and an optional action button,
/// so all pages share the same layout.
/// </summary>
public class PageHeaderViewModel
{
    public PageHeaderViewModel(string title, string? subtitle = null)
    {
        Title = title;
        Subtitle = subtitle;
    }

    public string Title { get; }
    public string? Subtitle { get; }

    /// <summary>Main action, e.g. "Find more events". Shown as a primary button when both are set.</summary>
    public string? ActionText { get; init; }
    public string? ActionUrl { get; init; }

    /// <summary>Optional second action, shown as an outline button.</summary>
    public string? SecondaryText { get; init; }
    public string? SecondaryUrl { get; init; }
}

/// <summary>The "nothing here yet" box (_EmptyState partial) used by every list page.</summary>
public class EmptyStateViewModel
{
    public EmptyStateViewModel(string title, string message)
    {
        Title = title;
        Message = message;
    }

    public string Title { get; }
    public string Message { get; }

    public string? ActionText { get; init; }
    public string? ActionUrl { get; init; }
    public string? SecondaryText { get; init; }
    public string? SecondaryUrl { get; init; }
}

/// <summary>Which colour legend the _StatusLegend partial shows.</summary>
public enum StatusLegendKind
{
    /// <summary>Registered / Cancelled (the API's enrolment statuses).</summary>
    Enrolment,

    /// <summary>Finished / DNF / DSQ.</summary>
    Result
}
