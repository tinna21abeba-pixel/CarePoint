using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.DTOs.Schedules;

/// <summary>
/// Request payload for adding a doctor day-off or leave range.
/// </summary>
public class CreateDoctorDayOffRequestDto
{
    [Required]
    public DateOnly StartDate { get; set; }

    [Required]
    public DateOnly EndDate { get; set; }

    [MaxLength(250)]
    public string? Reason { get; set; }
}
