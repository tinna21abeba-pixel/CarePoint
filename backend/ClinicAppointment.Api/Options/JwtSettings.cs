using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.Options;

/// <summary>
/// Strongly typed JWT configuration bound from configuration and User Secrets.
/// </summary>
public class JwtSettings
{
    public const string SectionName = "Jwt";

    [Required]
    [MinLength(32, ErrorMessage = "Jwt:Key must be at least 32 characters (256 bits) long.")]
    public string Key { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    [Range(1, 1440)]
    public int ExpirationMinutes { get; set; } = 60;

    [Required]
    public string CookieName { get; set; } = "clinic_auth_token";
}
