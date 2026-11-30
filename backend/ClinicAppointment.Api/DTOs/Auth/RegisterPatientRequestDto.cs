using System.ComponentModel.DataAnnotations;
using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Auth;

/// <summary>
/// Request payload for patient self-registration.
/// </summary>
public class RegisterPatientRequestDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [Phone]
    [MaxLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    public DateOnly DateOfBirth { get; set; }

    public Gender? Gender { get; set; }

    [Required]
    [MinLength(8)]
    [MaxLength(128)]
    [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$",
        ErrorMessage = "Password must be at least 8 characters and include uppercase, lowercase, and a number.")]
    public string Password { get; set; } = string.Empty;
}
