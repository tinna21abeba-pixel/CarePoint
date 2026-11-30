using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Models;

/// <summary>
/// Represents a doctor profile linked to a User account and a medical Specialty.
/// </summary>
[Index(nameof(UserId), IsUnique = true)]
public class Doctor
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid UserId { get; set; }

    [Required]
    public Guid SpecialtyId { get; set; }

    [MaxLength(2000)]
    public string? Bio { get; set; }

    [MaxLength(500)]
    public string? PhotoUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;

    [ForeignKey(nameof(SpecialtyId))]
    public Specialty Specialty { get; set; } = null!;

    public ICollection<DoctorSchedule> Schedules { get; set; } = new List<DoctorSchedule>();

    public ICollection<DoctorDayOff> DaysOff { get; set; } = new List<DoctorDayOff>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public ICollection<VisitNote> VisitNotes { get; set; } = new List<VisitNote>();
}
