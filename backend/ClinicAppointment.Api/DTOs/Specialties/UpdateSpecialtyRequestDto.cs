using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.DTOs.Specialties;

/// <summary>
/// Request payload for updating a medical specialty (Admin only).
/// </summary>
public class UpdateSpecialtyRequestDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    public bool? IsActive { get; set; }
}
