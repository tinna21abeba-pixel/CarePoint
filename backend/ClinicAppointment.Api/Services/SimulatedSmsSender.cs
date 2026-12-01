using ClinicAppointment.Api.Options;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace ClinicAppointment.Api.Services;

/// <summary>
/// Simulated SMS delivery service used for demonstration when no external SMS provider is configured.
/// </summary>
public class SimulatedSmsSender : ISmsSender
{
    private readonly NotificationSettings _settings;
    private readonly ILogger<SimulatedSmsSender> _logger;

    public SimulatedSmsSender(IOptions<NotificationSettings> options, ILogger<SimulatedSmsSender> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public Task<bool> SendSmsAsync(
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        if (!_settings.EnableSms || string.IsNullOrWhiteSpace(phoneNumber))
        {
            return Task.FromResult(false);
        }

        _logger.LogInformation(
            "[Simulated SMS ({Provider})] To: {PhoneNumber} | Message: {Message}",
            _settings.SmsProvider,
            phoneNumber,
            message);

        return Task.FromResult(true);
    }
}
