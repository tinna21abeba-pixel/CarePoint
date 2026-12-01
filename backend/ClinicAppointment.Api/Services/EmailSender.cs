using System.Net;
using System.Net.Mail;
using ClinicAppointment.Api.Options;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace ClinicAppointment.Api.Services;

/// <summary>
/// Sends emails via SMTP when SmtpHost is configured, or logs simulated email delivery for local demonstration.
/// </summary>
public class EmailSender : IEmailSender
{
    private readonly NotificationSettings _settings;
    private readonly ILogger<EmailSender> _logger;

    public EmailSender(IOptions<NotificationSettings> options, ILogger<EmailSender> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task<bool> SendEmailAsync(
        string recipientEmail,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        if (!_settings.EnableEmail || string.IsNullOrWhiteSpace(recipientEmail))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(_settings.SmtpHost))
        {
            _logger.LogInformation(
                "[Simulated Email] To: {Recipient} | Subject: {Subject} | Body: {Body}",
                recipientEmail,
                subject,
                body);
            return true;
        }

        try
        {
            using var message = new MailMessage(_settings.FromEmail, recipientEmail, subject, body);
            using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
            {
                EnableSsl = _settings.SmtpEnableSsl
            };

            if (!string.IsNullOrWhiteSpace(_settings.SmtpUsername))
            {
                client.Credentials = new NetworkCredential(_settings.SmtpUsername, _settings.SmtpPassword);
            }

            await client.SendMailAsync(message, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email notification to {Recipient}.", recipientEmail);
            return false;
        }
    }
}
