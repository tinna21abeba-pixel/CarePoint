using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Models;

/// <summary>
/// Represents a clinic patient.
/// Registered patients link to a User via UserId, while walk-in patients and dependents
/// may exist without a User login account (UserId is null).
/// </summary>
[Index(nameof(UserId), IsUnique = true)]
public class Patient
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Nullable and unique foreign key to User.
    /// Null for walk-in patients and dependents without login accounts.
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Used for walk-in patients and dependents who do not have a User account.
    /// </summary>
    [MaxLength(150)]
    public string? FullName { get; set; }

    /// <summary>
    /// Used for walk-in patients who do not have a User account.
    /// </summary>
    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public Gender? Gender { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }

    [InverseProperty(nameof(Dependent.GuardianPatient))]
    public ICollection<Dependent> Dependents { get; set; } = new List<Dependent>();

    [InverseProperty(nameof(Dependent.DependentPatient))]
    public ICollection<Dependent> Guardians { get; set; } = new List<Dependent>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public ICollection<VisitNote> VisitNotes { get; set; } = new List<VisitNote>();
}
