using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Models;

/// <summary>
/// Represents a scheduled appointment between a Patient and a Doctor.
/// StartTime and EndTime are stored in UTC.
/// </summary>
[Index(nameof(RescheduledFromId), IsUnique = true)]
[Index(nameof(DoctorId), nameof(StartTime))]
[Index(nameof(PatientId), nameof(StartTime))]
public class Appointment
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid PatientId { get; set; }

    [Required]
    public Guid DoctorId { get; set; }

    [Required]
    public DateTime StartTime { get; set; }

    [Required]
    public DateTime EndTime { get; set; }

    [Required]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Confirmed;

    [MaxLength(500)]
    public string? VisitReason { get; set; }

    [MaxLength(500)]
    public string? CancellationReason { get; set; }

    /// <summary>
    /// Self-referencing foreign key linking a rescheduled appointment to the original cancelled appointment.
    /// </summary>
    public Guid? RescheduledFromId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(PatientId))]
    public Patient Patient { get; set; } = null!;

    [ForeignKey(nameof(DoctorId))]
    public Doctor Doctor { get; set; } = null!;

    [ForeignKey(nameof(RescheduledFromId))]
    public Appointment? RescheduledFrom { get; set; }

    [InverseProperty(nameof(RescheduledFrom))]
    public Appointment? RescheduledTo { get; set; }

    public VisitNote? VisitNote { get; set; }

    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
