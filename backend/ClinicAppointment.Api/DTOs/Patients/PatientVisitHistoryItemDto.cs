using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Patients;

/// <summary>
/// Represents one visit entry in a patient's appointment and visit history.
/// VisitSummary is populated only when the caller is authorized to read the visit note.
/// </summary>
public class PatientVisitHistoryItemDto
{
    public Guid AppointmentId { get; set; }
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string SpecialtyName { get; set; } = string.Empty;
    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public AppointmentStatus Status { get; set; }
    public string? VisitReason { get; set; }
    public string? CancellationReason { get; set; }
    public string? VisitSummary { get; set; }
}
