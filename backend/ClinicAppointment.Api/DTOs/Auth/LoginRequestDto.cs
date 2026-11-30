using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.DTOs.Auth;

/// <summary>
/// Request payload for authenticating any user role (Patient, Doctor, Receptionist, Admin).
/// </summary>
public class LoginRequestDto
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
