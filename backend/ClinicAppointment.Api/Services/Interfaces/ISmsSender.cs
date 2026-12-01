namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Abstraction for delivering SMS notifications (real provider or simulated demonstration sender).
/// </summary>
public interface ISmsSender
{
    Task<bool> SendSmsAsync(
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default);
}
