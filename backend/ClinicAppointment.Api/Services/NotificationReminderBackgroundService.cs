using ClinicAppointment.Api.Options;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace ClinicAppointment.Api.Services;

/// <summary>
/// Periodically dispatches scheduled 24-hour appointment reminders and any due pending notifications.
/// </summary>
public class NotificationReminderBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NotificationSettings _settings;
    private readonly ILogger<NotificationReminderBackgroundService> _logger;

    public NotificationReminderBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<NotificationSettings> options,
        ILogger<NotificationReminderBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(_settings.ReminderPollIntervalSeconds);
        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                var summary = await notificationService.ProcessDueNotificationsAsync(stoppingToken);

                if (summary.ProcessedCount > 0)
                {
                    _logger.LogInformation(
                        "Processed {Processed} due notifications: {Sent} sent, {Failed} failed, {Cancelled} cancelled.",
                        summary.ProcessedCount,
                        summary.SentCount,
                        summary.FailedCount,
                        summary.CancelledCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while processing due appointment notifications.");
            }
        }
    }
}
