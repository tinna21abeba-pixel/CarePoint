namespace ClinicAppointment.Api.Models.Enums;

/// <summary>
/// Tracks the delivery state of a notification.
/// </summary>
public enum NotificationStatus
{
    Pending = 0,
    Sent = 1,
    Failed = 2,
    Cancelled = 3
}
