using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Models;

/// <summary>
/// Represents a medical specialty (e.g., Cardiology, Pediatrics) used to categorize doctors.
/// </summary>
[Index(nameof(Name), IsUnique = true)]
public class Specialty
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();
}
