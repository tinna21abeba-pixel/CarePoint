using ClinicAppointment.Api.DTOs.Auth;

namespace ClinicAppointment.Api.Services.Interfaces;

public record AuthOperationResult(
    bool Succeeded,
    int StatusCode,
    string? ErrorMessage = null,
    AuthResponseDto? Response = null,
    string? Token = null,
    DateTime? ExpiresAtUtc = null)
{
    public static AuthOperationResult Success(
        int statusCode,
        AuthResponseDto response,
        string token,
        DateTime expiresAtUtc) =>
        new(true, statusCode, null, response, token, expiresAtUtc);

    public static AuthOperationResult Failure(int statusCode, string errorMessage) =>
        new(false, statusCode, errorMessage);
}

/// <summary>
/// Handles patient registration, login authentication, current-user lookup, and logout auditing.
/// </summary>
public interface IAuthService
{
    Task<AuthOperationResult> RegisterPatientAsync(
        RegisterPatientRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AuthOperationResult> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CurrentUserResponseDto?> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task RecordLogoutAsync(Guid userId, CancellationToken cancellationToken = default);
}
