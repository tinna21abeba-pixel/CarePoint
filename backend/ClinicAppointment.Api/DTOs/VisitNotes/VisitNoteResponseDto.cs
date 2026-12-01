namespace ClinicAppointment.Api.DTOs.VisitNotes;

/// <summary>
/// Represents a private medical visit note readable only by the treating doctor and the patient.
/// </summary>
public class VisitNoteResponseDto
{
    public Guid VisitNoteId { get; set; }
    public Guid AppointmentId { get; set; }
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public DateTime AppointmentStartTimeUtc { get; set; }
    public string Note { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
