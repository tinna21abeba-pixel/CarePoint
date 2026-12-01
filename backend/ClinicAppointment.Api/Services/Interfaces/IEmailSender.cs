namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Abstraction for delivering email notifications.
/// </summary>
public interface IEmailSender
{
    Task<bool> SendEmailAsync(
        string recipientEmail,
        string subject,
        string body,
        CancellationToken cancellationToken = default);
}
