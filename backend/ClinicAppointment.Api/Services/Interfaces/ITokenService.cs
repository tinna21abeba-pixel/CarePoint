using ClinicAppointment.Api.Models;

namespace ClinicAppointment.Api.Services.Interfaces;

public record TokenResult(string Token, DateTime ExpiresAtUtc);

/// <summary>
/// Generates signed JWT tokens for authenticated users across all clinic roles.
/// </summary>
public interface ITokenService
{
    TokenResult GenerateToken(User user);
}
