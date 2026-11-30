using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Auth;

/// <summary>
/// Safe authentication response returned after registration or login.
/// The JWT itself is delivered in an httpOnly cookie rather than the JSON body.
/// </summary>
public class AuthResponseDto
{
    public Guid UserId { get; set; }
    public Guid? PatientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public string Message { get; set; } = string.Empty;
}
