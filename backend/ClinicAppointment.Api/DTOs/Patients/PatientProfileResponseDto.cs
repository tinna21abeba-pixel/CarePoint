using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Patients;

/// <summary>
/// Represents a patient's profile details for both registered and walk-in patients.
/// </summary>
public class PatientProfileResponseDto
{
    public Guid PatientId { get; set; }
    public Guid? UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public Gender? Gender { get; set; }
    public bool IsWalkIn { get; set; }
    public DateTime CreatedAt { get; set; }
}
