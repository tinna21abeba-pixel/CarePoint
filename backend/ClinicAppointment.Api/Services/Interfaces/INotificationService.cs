using ClinicAppointment.Api.DTOs.Notifications;
using ClinicAppointment.Api.Models;

namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Coordinates queueing, cancelling, dispatching, and querying Email/SMS notifications and 24-hour reminders.
/// </summary>
public interface INotificationService
{
    Task QueueBookingNotificationsAsync(
        Appointment appointment,
        string doctorName,
        CancellationToken cancellationToken = default);

    Task QueueCancellationNotificationsAsync(
        Appointment appointment,
        string doctorName,
        string? cancellationReason,
        CancellationToken cancellationToken = default);

    Task QueueRescheduleNotificationsAsync(
        Appointment oldAppointment,
        Appointment newAppointment,
        string doctorName,
        CancellationToken cancellationToken = default);

    Task DispatchForAppointmentAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    Task<NotificationDispatchSummaryDto> ProcessDueNotificationsAsync(
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<NotificationResponseDto>>> GetMyNotificationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<NotificationResponseDto>>> GetAppointmentNotificationsAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default);
}
