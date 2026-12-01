using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.DTOs.Appointments;

/// <summary>
/// Request payload for rescheduling a Confirmed appointment to a new slot.
/// </summary>
public class RescheduleAppointmentRequestDto
{
    [Required]
    public DateTime NewStartTimeUtc { get; set; }

    public Guid? NewDoctorId { get; set; }

    [MaxLength(500)]
    public string? VisitReason { get; set; }
}
