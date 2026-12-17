using System.ComponentModel.DataAnnotations;

namespace FinishLine.API.Dtos;

/// <summary>Data needed to create or update a category, e.g. "Under 20", "Senior" or "10km".</summary>
public class CategoryRequest
{
    /// <example>10km Senior</example>
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <example>10</example>
    [Required, Range(typeof(decimal), "0.01", "999.99")]
    public decimal? DistanceKm { get; set; }

    /// <summary>Maximum number of participants allowed.</summary>
    /// <example>150</example>
    [Required, Range(1, 100000)]
    public int? MaxParticipants { get; set; }
}

/// <summary>A category as returned by the API.</summary>
public class CategoryResponse
{
    public int CategoryId { get; set; }
    public int EventId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal DistanceKm { get; set; }
    public int MaxParticipants { get; set; }

    /// <summary>Number of active (Registered) enrolments.</summary>
    public int EnrolledCount { get; set; }

    public int SpotsLeft { get; set; }
}
