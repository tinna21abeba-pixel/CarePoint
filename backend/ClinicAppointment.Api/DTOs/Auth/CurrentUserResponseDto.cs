using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Auth;

/// <summary>
/// Profile details returned for the currently authenticated user.
/// </summary>
public class CurrentUserResponseDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
}
