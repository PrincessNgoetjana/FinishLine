using System.ComponentModel.DataAnnotations;
using FinishLine.API.Models;

namespace FinishLine.API.Dtos;

/// <summary>Details needed to create a new account.</summary>
public class RegisterRequest
{
    /// <example>Princess Ngoetjana</example>
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <example>princess@example.com</example>
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>At least 8 characters.</summary>
    /// <example>Password123!</example>
    [Required, MinLength(8), MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    /// <summary>Organiser or Participant.</summary>
    /// <example>Participant</example>
    [Required]
    public UserRole? Role { get; set; }

    /// <summary>Optional - only saved for Organisers.</summary>
    /// <example>0712345678</example>
    [MaxLength(20)]
    public string? Phone { get; set; }

    /// <summary>Optional - only saved for Participants (yyyy-MM-dd).</summary>
    /// <example>2000-05-20</example>
    public DateOnly? DateOfBirth { get; set; }
}

/// <summary>Login credentials.</summary>
public class LoginRequest
{
    /// <example>thabo.mokoena@finishline.co.za</example>
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <example>Password123!</example>
    [Required]
    public string Password { get; set; } = string.Empty;
}

/// <summary>Returned after a successful register or login.</summary>
public class AuthResponse
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }

    /// <summary>Blob URL of the profile picture, or null (used for the navbar avatar).</summary>
    public string? ProfilePictureUrl { get; set; }
}
