using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.DTOs.Schedules;

/// <summary>
/// Request payload for creating or updating a doctor's weekly working schedule block.
/// </summary>
public class UpsertDoctorScheduleRequestDto
{
    [Required]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public TimeOnly EndTime { get; set; }

    [Required]
    [Range(5, 240)]
    public int AppointmentDuration { get; set; } = 30;

    public bool IsActive { get; set; } = true;
}
