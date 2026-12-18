using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.DTOs.Doctors;

/// <summary>
/// Request payload for creating a doctor account and profile (Admin only).
/// </summary>
public class CreateDoctorRequestDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Phone]
    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [Required]
    [MinLength(8)]
    [MaxLength(128)]
    [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$",
        ErrorMessage = "Password must be at least 8 characters and include uppercase, lowercase, and a number.")]
    public string Password { get; set; } = string.Empty;

    [Required]
    public Guid SpecialtyId { get; set; }

    [MaxLength(2000)]
    public string? Bio { get; set; }

    [MaxLength(500)]
    [RegularExpression(
        @"^(https?://.+|/api/uploads/.+|/images/.+)$",
        ErrorMessage = "PhotoUrl must be an http(s) URL or an uploaded /api/uploads/ path.")]
    public string? PhotoUrl { get; set; }
}
