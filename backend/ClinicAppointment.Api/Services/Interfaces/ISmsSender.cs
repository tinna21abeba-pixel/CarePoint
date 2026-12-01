namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Abstraction for delivering SMS notifications.
/// </summary>
public interface ISmsSender
{
    Task<bool> SendSmsAsync(
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default);
}
