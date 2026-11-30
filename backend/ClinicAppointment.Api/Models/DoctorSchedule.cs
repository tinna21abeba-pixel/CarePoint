using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Models;

/// <summary>
/// Defines a doctor's recurring weekly working hours and slot duration.
/// </summary>
[Index(nameof(DoctorId), nameof(DayOfWeek))]
public class DoctorSchedule
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid DoctorId { get; set; }

    [Required]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public TimeOnly EndTime { get; set; }

    /// <summary>
    /// Length of each appointment slot in minutes.
    /// </summary>
    [Required]
    [Range(5, 240)]
    public int AppointmentDuration { get; set; } = 30;

    public bool IsActive { get; set; } = true;

    // Navigation properties
    [ForeignKey(nameof(DoctorId))]
    public Doctor Doctor { get; set; } = null!;
}
