using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Patients;

/// <summary>
/// Represents a dependent patient managed by a guardian.
/// </summary>
public class DependentResponseDto
{
    public Guid DependentId { get; set; }
    public Guid DependentPatientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public Gender? Gender { get; set; }
    public string Relationship { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
