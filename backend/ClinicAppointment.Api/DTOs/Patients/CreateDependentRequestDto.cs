using System.ComponentModel.DataAnnotations;
using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Patients;

/// <summary>
/// Request payload for adding a dependent under the logged-in guardian patient.
/// </summary>
public class CreateDependentRequestDto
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
