using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.DTOs.Appointments;

/// <summary>
/// Request payload for booking a clinic appointment.
/// PatientId may be omitted when a logged-in patient books for themselves.
/// </summary>
public class CreateAppointmentRequestDto
{
    public Guid? PatientId { get; set; }

    [Required]
    public Guid DoctorId { get; set; }

    [Required]
    public DateTime StartTimeUtc { get; set; }

    [MaxLength(500)]
    public string? VisitReason { get; set; }
}
