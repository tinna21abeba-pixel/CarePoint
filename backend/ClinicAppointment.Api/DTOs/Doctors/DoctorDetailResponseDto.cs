namespace ClinicAppointment.Api.DTOs.Doctors;

/// <summary>
/// Detailed doctor profile view. Private contact fields are populated only for Admins or the owning Doctor.
/// </summary>
public class DoctorDetailResponseDto
{
    public Guid DoctorId { get; set; }
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public Guid SpecialtyId { get; set; }
    public string SpecialtyName { get; set; } = string.Empty;
    public string? SpecialtyDescription { get; set; }
    public string? Bio { get; set; }
    public string? PhotoUrl { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
