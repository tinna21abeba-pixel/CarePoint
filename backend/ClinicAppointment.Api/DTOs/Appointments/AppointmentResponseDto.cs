using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Appointments;

/// <summary>
/// Represents an appointment and its linked reschedule metadata.
/// </summary>
public class AppointmentResponseDto
{
    public Guid AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string SpecialtyName { get; set; } = string.Empty;
    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public AppointmentStatus Status { get; set; }
    public string? VisitReason { get; set; }
    public string? CancellationReason { get; set; }
    public Guid? RescheduledFromId { get; set; }
    public DateTime CreatedAt { get; set; }
}
