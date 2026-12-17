using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinishLine.API.Models;

/// <summary>A race event owned by an organiser.</summary>
public class Event
{
    [Key]
    public int EventID { get; set; }

    public int OrganiserID { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    public DateOnly EventDate { get; set; }

    [Required, MaxLength(200)]
    public string Location { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    /// <summary>Main race distance in km (added in Part 2 per the brief).</summary>
    [Column(TypeName = "decimal(5,2)")]
    public decimal DistanceKm { get; set; }

    /// <summary>Run, Walk or Cycle (added in Part 2 per the brief).</summary>
    public EventType EventType { get; set; }

    /// <summary>Blob URL of the event's banner image (added in Part 3).</summary>
    [MaxLength(500)]
    public string? BannerImageUrl { get; set; }

    public Organiser? Organiser { get; set; }
    public ICollection<Category> Categories { get; set; } = new List<Category>();
}
