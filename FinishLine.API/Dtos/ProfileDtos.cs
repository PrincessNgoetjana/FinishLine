using System.ComponentModel.DataAnnotations;
using FinishLine.API.Models;

namespace FinishLine.API.Dtos;

/// <summary>The logged-in user's profile.</summary>
public class ProfileResponse
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }

    /// <summary>Organisers only.</summary>
    public string? Phone { get; set; }

    /// <summary>Participants only.</summary>
    public DateOnly? DateOfBirth { get; set; }

    /// <summary>Blob URL of the profile picture, or null if none has been uploaded.</summary>
    public string? ProfilePictureUrl { get; set; }
}

/// <summary>Profile fields the user may change. Email and role cannot be changed.</summary>
public class UpdateProfileRequest
{
    /// <example>Thabo Mokoena</example>
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Only saved for Organisers.</summary>
    /// <example>0711234567</example>
    [MaxLength(20)]
    public string? Phone { get; set; }

    /// <summary>Only saved for Participants (yyyy-MM-dd).</summary>
    /// <example>1995-03-14</example>
    public DateOnly? DateOfBirth { get; set; }
}
