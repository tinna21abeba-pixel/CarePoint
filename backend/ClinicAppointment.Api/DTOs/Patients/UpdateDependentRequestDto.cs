using System.ComponentModel.DataAnnotations;
using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Patients;

/// <summary>
/// Request payload for updating an existing dependent managed by the logged-in patient.
/// </summary>
public class UpdateDependentRequestDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Phone]
    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public Gender? Gender { get; set; }

    [Required]
    [MinLength(2)]
    [MaxLength(50)]
    public string Relationship { get; set; } = string.Empty;
}
