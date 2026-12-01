using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.Options;

/// <summary>
/// Configurable notification, email, SMS, and 24-hour reminder settings.
/// Sensitive credentials (SmtpPassword, SmsApiKey) must be supplied only via User Secrets or environment variables.
/// </summary>
public class NotificationSettings
{
    public const string SectionName = "Notifications";

    public bool EnableEmail { get; set; } = true;

    public bool EnableSms { get; set; } = true;

    /// <summary>
    /// Selects the SMS provider implementation (e.g., "Simulated" when no external SMS gateway is configured).
    /// </summary>
    [Required]
    public string SmsProvider { get; set; } = "Simulated";

    public string? SmtpHost { get; set; }

    [Range(1, 65535)]
    public int SmtpPort { get; set; } = 587;

    public bool SmtpEnableSsl { get; set; } = true;

    public string? SmtpUsername { get; set; }

    public string? SmtpPassword { get; set; }

    public string FromEmail { get; set; } = "no-reply@clinic.local";

    public string? SmsApiUrl { get; set; }

    public string? SmsApiKey { get; set; }

    public string? SmsSenderId { get; set; }

    [Range(1, 168)]
    public int ReminderLeadTimeHours { get; set; } = 24;

    [Range(5, 3600)]
    public int ReminderPollIntervalSeconds { get; set; } = 60;
}
