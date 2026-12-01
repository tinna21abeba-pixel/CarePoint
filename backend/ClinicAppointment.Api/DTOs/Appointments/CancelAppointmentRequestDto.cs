using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.DTOs.Appointments;

/// <summary>
/// Request payload for cancelling an appointment.
/// CancellationReason is required when cancelled by a Doctor.
/// </summary>
public class CancelAppointmentRequestDto
{
    [MaxLength(500)]
    public string? CancellationReason { get; set; }
}
