using System.ComponentModel.DataAnnotations;

namespace FinishLine.API.Models;

/// <summary>A user who creates and manages race events.</summary>
public class Organiser
{
    [Key]
    public int OrganiserID { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Hashed password - the plain password is never stored.</summary>
    [Required, MaxLength(256)]
    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Phone { get; set; }

    /// <summary>Blob URL of the user's profile picture (added in Part 3).</summary>
    [MaxLength(500)]
    public string? ProfilePictureUrl { get; set; }

    public ICollection<Event> Events { get; set; } = new List<Event>();
}
