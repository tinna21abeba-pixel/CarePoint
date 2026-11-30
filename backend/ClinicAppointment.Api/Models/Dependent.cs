using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Models;

/// <summary>
/// Links a guardian Patient to a dependent Patient (such as a child) whose appointments they manage.
/// </summary>
[Index(nameof(GuardianPatientId), nameof(DependentPatientId), IsUnique = true)]
public class Dependent
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid GuardianPatientId { get; set; }

    [Required]
    public Guid DependentPatientId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Relationship { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(GuardianPatientId))]
    public Patient GuardianPatient { get; set; } = null!;

    [ForeignKey(nameof(DependentPatientId))]
    public Patient DependentPatient { get; set; } = null!;
}
