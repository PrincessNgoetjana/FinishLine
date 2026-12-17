using System.ComponentModel.DataAnnotations;
using FinishLine.Web.Models.Api;

namespace FinishLine.Web.Models;

/// <summary>Filters on the upcoming events page.</summary>
public class EventFilterViewModel
{
    public string? Location { get; set; }

    [Display(Name = "Type")]
    public EventType? EventType { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "From")]
    public DateOnly? FromDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "To")]
    public DateOnly? ToDate { get; set; }

    public bool IsActive => !string.IsNullOrWhiteSpace(Location) || EventType.HasValue || FromDate.HasValue || ToDate.HasValue;
}

public class EventListViewModel
{
    public EventFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<EventResponse> Events { get; set; } = [];
}

public class EventDetailsViewModel
{
    public EventResponse Event { get; set; } = new();
    public IReadOnlyList<CategoryResponse> Categories { get; set; } = [];

    /// <summary>The participant's active enrolment in this event, if any.</summary>
    public EnrolmentResponse? MyEnrolment { get; set; }

    [Display(Name = "Category")]
    public int? SelectedCategoryId { get; set; }

    public bool IsUpcoming => Event.EventDate >= DateOnly.FromDateTime(DateTime.Today);
}

/// <summary>Create / edit event form (organisers).</summary>
public class EventFormViewModel
{
    public int? EventId { get; set; }

    [Required(ErrorMessage = "Please enter the event name.")]
    [StringLength(150)]
    [Display(Name = "Event name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Please choose the event date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Event date")]
    public DateOnly? EventDate { get; set; }

    [Required(ErrorMessage = "Please enter the location.")]
    [StringLength(200)]
    public string Location { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the distance.")]
    [Range(typeof(decimal), "0.01", "999.99", ErrorMessage = "Distance must be between 0.01 and 999.99 km.")]
    [Display(Name = "Distance (km)")]
    public decimal? DistanceKm { get; set; }

    [Required(ErrorMessage = "Please choose the event type.")]
    [Display(Name = "Event type")]
    public EventType? EventType { get; set; }

    [Display(Name = "Banner image")]
    public IFormFile? Banner { get; set; }

    /// <summary>Current banner (edit only).</summary>
    public string? BannerImageUrl { get; set; }
}

public class CategoryFormViewModel
{
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Please enter a category name, e.g. \"10km Senior\" or \"Under 20\".")]
    [StringLength(100)]
    [Display(Name = "Category name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the distance.")]
    [Range(typeof(decimal), "0.01", "999.99", ErrorMessage = "Distance must be between 0.01 and 999.99 km.")]
    [Display(Name = "Distance (km)")]
    public decimal? DistanceKm { get; set; }

    [Required(ErrorMessage = "Please enter the maximum number of participants.")]
    [Range(1, 100000, ErrorMessage = "Max participants must be between 1 and 100 000.")]
    [Display(Name = "Max participants")]
    public int? MaxParticipants { get; set; }
}

public class CategoriesPageViewModel
{
    public EventResponse Event { get; set; } = new();
    public IReadOnlyList<CategoryResponse> Categories { get; set; } = [];

    /// <summary>The add-category form (or the edit form when CategoryId is set).</summary>
    public CategoryFormViewModel Form { get; set; } = new();
}
