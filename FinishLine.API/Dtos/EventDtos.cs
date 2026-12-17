using System.ComponentModel.DataAnnotations;
using FinishLine.API.Models;

namespace FinishLine.API.Dtos;

/// <summary>Data needed to create or update an event.</summary>
public class EventRequest
{
    /// <example>Soweto Spring Run</example>
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Date of the event (yyyy-MM-dd).</summary>
    /// <example>2026-11-21</example>
    [Required]
    public DateOnly? EventDate { get; set; }

    /// <example>Soweto, Orlando Stadium</example>
    [Required, MaxLength(200)]
    public string Location { get; set; } = string.Empty;

    /// <example>A community road race through Soweto.</example>
    [MaxLength(1000)]
    public string? Description { get; set; }

    /// <summary>Main distance in km.</summary>
    /// <example>10</example>
    [Required, Range(typeof(decimal), "0.01", "999.99")]
    public decimal? DistanceKm { get; set; }

    /// <summary>Run, Walk or Cycle.</summary>
    /// <example>Run</example>
    [Required]
    public EventType? EventType { get; set; }
}

/// <summary>An event as returned by the API.</summary>
public class EventResponse
{
    public int EventId { get; set; }
    public int OrganiserId { get; set; }
    public string OrganiserName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateOnly EventDate { get; set; }
    public string Location { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal DistanceKm { get; set; }
    public EventType EventType { get; set; }
    public int CategoryCount { get; set; }

    /// <summary>Total active (Registered) enrolments across all of the event's categories.</summary>
    public int EnrolmentCount { get; set; }

    /// <summary>Blob URL of the banner image, or null if none has been uploaded.</summary>
    public string? BannerImageUrl { get; set; }
}
