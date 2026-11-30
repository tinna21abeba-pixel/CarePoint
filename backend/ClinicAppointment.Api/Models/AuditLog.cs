using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Models;

/// <summary>
/// Records important system actions (logins, bookings, schedule changes, record views) for auditing.
/// </summary>
[Index(nameof(UserId), nameof(CreatedAt))]
[Index(nameof(EntityName), nameof(EntityId))]
public class AuditLog
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Nullable to allow logging system-triggered jobs or unauthenticated events (e.g., failed login).
    /// </summary>
    public Guid? UserId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Action { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string EntityName { get; set; } = string.Empty;

    public Guid? EntityId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Optional JSON metadata describing the audited event (mapped to jsonb in PostgreSQL).
    /// </summary>
    public string? Details { get; set; }

    // Navigation properties
    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }
}
