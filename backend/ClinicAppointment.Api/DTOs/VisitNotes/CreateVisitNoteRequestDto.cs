using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.DTOs.VisitNotes;

/// <summary>
/// Request payload for a treating doctor creating a private visit note for a completed appointment.
/// </summary>
public class CreateVisitNoteRequestDto
{
    [Required]
    public Guid AppointmentId { get; set; }

    [Required]
    [MinLength(1)]
    [MaxLength(4000)]
    public string Note { get; set; } = string.Empty;
}
