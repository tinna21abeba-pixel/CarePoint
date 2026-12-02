using System.ComponentModel.DataAnnotations;
using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Staff;

public class CreateStaffRequestDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Phone]
    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [Required]
    [MinLength(8)]
    [MaxLength(128)]
    [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$",
        ErrorMessage = "Password must be at least 8 characters and include uppercase, lowercase, and a number.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Staff role to assign (Receptionist or Admin). Doctors are created via POST /api/doctors.
    /// </summary>
    [Required]
    public UserRole Role { get; set; } = UserRole.Receptionist;
}

public class UpdateUserStatusRequestDto
{
    [Required]
    public bool IsActive { get; set; }
}

public class StaffAccountResponseDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
