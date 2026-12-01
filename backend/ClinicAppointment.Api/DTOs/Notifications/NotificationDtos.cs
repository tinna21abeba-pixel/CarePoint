using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Notifications;

public class NotificationResponseDto
{
    public Guid NotificationId { get; set; }
    public Guid PatientId { get; set; }
    public Guid AppointmentId { get; set; }
    public NotificationType Type { get; set; }
    public NotificationChannel Channel { get; set; }
    public string Message { get; set; } = string.Empty;
    public NotificationStatus Status { get; set; }
    public DateTime? ScheduledAtUtc { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class NotificationDispatchSummaryDto
{
    public int ProcessedCount { get; set; }
    public int SentCount { get; set; }
    public int FailedCount { get; set; }
    public int CancelledCount { get; set; }
}
