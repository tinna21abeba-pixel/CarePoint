using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.DTOs.Doctors;

/// <summary>
/// Request payload for updating a doctor profile (Admin for any doctor; Doctor for own profile).
/// </summary>
public class UpdateDoctorRequestDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Phone]
    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    /// <summary>
    /// Only Admin may reassign a doctor's specialty.
    /// </summary>
    public Guid? SpecialtyId { get; set; }

    [MaxLength(2000)]
    public string? Bio { get; set; }

    [MaxLength(500)]
    [RegularExpression(
        @"^(https?://.+|/api/uploads/.+|/images/.+)$",
        ErrorMessage = "PhotoUrl must be an http(s) URL or an uploaded /api/uploads/ path.")]
    public string? PhotoUrl { get; set; }

    /// <summary>
    /// Only Admin may activate or deactivate a doctor account.
    /// </summary>
    public bool? IsActive { get; set; }
}
