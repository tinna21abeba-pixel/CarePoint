using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.DTOs.VisitNotes;

/// <summary>
/// Request payload for updating an existing visit note.
/// </summary>
public class UpdateVisitNoteRequestDto
{
    [Required]
    [MinLength(1)]
    [MaxLength(4000)]
    public string Note { get; set; } = string.Empty;
}
