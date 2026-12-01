using System.ComponentModel.DataAnnotations;
using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Patients;

/// <summary>
/// Request payload for a receptionist registering a walk-in patient without a login account.
/// </summary>
public class RegisterWalkInPatientRequestDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [Phone]
    [MaxLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    public DateOnly? DateOfBirth { get; set; }

    public Gender? Gender { get; set; }
}
