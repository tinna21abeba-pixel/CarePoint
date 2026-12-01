using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Notifications;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Options;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClinicAppointment.Api.Services;

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly IEmailSender _emailSender;
    private readonly ISmsSender _smsSender;
    private readonly NotificationSettings _settings;
    private readonly TimeProvider _timeProvider;

    public NotificationService(
        ApplicationDbContext context,
        IEmailSender emailSender,
        ISmsSender smsSender,
        IOptions<NotificationSettings> options,
        TimeProvider timeProvider)
    {
        _context = context;
        _emailSender = emailSender;
        _smsSender = smsSender;
        _settings = options.Value;
        _timeProvider = timeProvider;
    }

    public async Task QueueBookingNotificationsAsync(
        Appointment appointment,
        string doctorName,
        CancellationToken cancellationToken = default)
    {
        var contact = await ResolvePatientContactAsync(appointment.PatientId, cancellationToken);
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var confirmationMsg =
            $"Booking confirmed: appointment with {doctorName} on {appointment.StartTime:yyyy-MM-dd HH:mm} UTC.";

        QueueAcrossEnabledChannels(
            appointment.PatientId,
            appointment.Id,
            NotificationType.BookingConfirmation,
            confirmationMsg,
            scheduledAtUtc: nowUtc,
            contact);

        await QueueReminderIfApplicableAsync(appointment, doctorName, contact, nowUtc);
    }

    public async Task QueueCancellationNotificationsAsync(
        Appointment appointment,
        string doctorName,
        string? cancellationReason,
        CancellationToken cancellationToken = default)
    {
        await CancelPendingRemindersAsync(appointment.Id, cancellationToken);

        var contact = await ResolvePatientContactAsync(appointment.PatientId, cancellationToken);
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var cancelMsg = string.IsNullOrWhiteSpace(cancellationReason)
            ? $"Appointment cancelled: your visit with {doctorName} on {appointment.StartTime:yyyy-MM-dd HH:mm} UTC has been cancelled."
            : $"Appointment cancelled: your visit with {doctorName} on {appointment.StartTime:yyyy-MM-dd HH:mm} UTC has been cancelled. Reason: {cancellationReason}";

        QueueAcrossEnabledChannels(
            appointment.PatientId,
            appointment.Id,
            NotificationType.Cancellation,
            cancelMsg,
            scheduledAtUtc: nowUtc,
            contact);
    }

    public async Task QueueRescheduleNotificationsAsync(
        Appointment oldAppointment,
        Appointment newAppointment,
        string doctorName,
        CancellationToken cancellationToken = default)
    {
        await CancelPendingRemindersAsync(oldAppointment.Id, cancellationToken);

        var contact = await ResolvePatientContactAsync(newAppointment.PatientId, cancellationToken);
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var rescheduleMsg =
            $"Appointment rescheduled: your visit with {doctorName} has been moved from {oldAppointment.StartTime:yyyy-MM-dd HH:mm} UTC to {newAppointment.StartTime:yyyy-MM-dd HH:mm} UTC.";

        QueueAcrossEnabledChannels(
            newAppointment.PatientId,
            newAppointment.Id,
            NotificationType.Reschedule,
            rescheduleMsg,
            scheduledAtUtc: nowUtc,
            contact);

        await QueueReminderIfApplicableAsync(newAppointment, doctorName, contact, nowUtc);
    }

    public async Task DispatchForAppointmentAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var dueNotifications = await _context.Notifications
            .Include(n => n.Appointment)
            .Where(n =>
                n.AppointmentId == appointmentId &&
                n.Status == NotificationStatus.Pending &&
                (n.ScheduledAt == null || n.ScheduledAt <= nowUtc))
            .ToListAsync(cancellationToken);

        if (dueNotifications.Count == 0)
        {
            return;
        }

        await DispatchBatchAsync(dueNotifications, nowUtc, cancellationToken);
    }

    public async Task<NotificationDispatchSummaryDto> ProcessDueNotificationsAsync(
        CancellationToken cancellationToken = default)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var dueNotifications = await _context.Notifications
            .Include(n => n.Appointment)
            .Where(n =>
                n.Status == NotificationStatus.Pending &&
                (n.ScheduledAt == null || n.ScheduledAt <= nowUtc))
            .OrderBy(n => n.ScheduledAt ?? n.CreatedAt)
            .ToListAsync(cancellationToken);

        return await DispatchBatchAsync(dueNotifications, nowUtc, cancellationToken);
    }

    public async Task<ServiceResult<IReadOnlyList<NotificationResponseDto>>> GetMyNotificationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var patientId = await _context.Patients
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (patientId is null)
        {
            return ServiceResult<IReadOnlyList<NotificationResponseDto>>.Failure(
                StatusCodes.Status404NotFound,
                "Patient profile not found.");
        }

        var items = await _context.Notifications
            .AsNoTracking()
            .Where(n =>
                n.PatientId == patientId.Value ||
                _context.Dependents.Any(d =>
                    d.GuardianPatientId == patientId.Value &&
                    d.DependentPatientId == n.PatientId))
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => MapToDto(n))
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<NotificationResponseDto>>.Success(
            StatusCodes.Status200OK,
            items);
    }

    public async Task<ServiceResult<IReadOnlyList<NotificationResponseDto>>> GetAppointmentNotificationsAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        var exists = await _context.Appointments
            .AsNoTracking()
            .AnyAsync(a => a.Id == appointmentId, cancellationToken);

        if (!exists)
        {
            return ServiceResult<IReadOnlyList<NotificationResponseDto>>.Failure(
                StatusCodes.Status404NotFound,
                "Appointment not found.");
        }

        var items = await _context.Notifications
            .AsNoTracking()
            .Where(n => n.AppointmentId == appointmentId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => MapToDto(n))
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<NotificationResponseDto>>.Success(
            StatusCodes.Status200OK,
            items);
    }

    private Task QueueReminderIfApplicableAsync(
        Appointment appointment,
        string doctorName,
        PatientContact contact,
        DateTime nowUtc)
    {
        var reminderTimeUtc = appointment.StartTime.AddHours(-_settings.ReminderLeadTimeHours);
        if (reminderTimeUtc <= nowUtc)
        {
            // Appointment is less than 24 hours away; skip future 24h reminder.
            return Task.CompletedTask;
        }

        var reminderMsg =
            $"Reminder: you have an upcoming appointment with {doctorName} in {_settings.ReminderLeadTimeHours} hours at {appointment.StartTime:yyyy-MM-dd HH:mm} UTC.";

        QueueAcrossEnabledChannels(
            appointment.PatientId,
            appointment.Id,
            NotificationType.Reminder24Hour,
            reminderMsg,
            scheduledAtUtc: reminderTimeUtc,
            contact);

        return Task.CompletedTask;
    }

    private async Task CancelPendingRemindersAsync(Guid appointmentId, CancellationToken cancellationToken)
    {
        var pendingReminders = await _context.Notifications
            .Where(n =>
                n.AppointmentId == appointmentId &&
                n.Type == NotificationType.Reminder24Hour &&
                n.Status == NotificationStatus.Pending)
            .ToListAsync(cancellationToken);

        foreach (var reminder in pendingReminders)
        {
            reminder.Status = NotificationStatus.Cancelled;
        }
    }

    private void QueueAcrossEnabledChannels(
        Guid patientId,
        Guid appointmentId,
        NotificationType type,
        string message,
        DateTime scheduledAtUtc,
        PatientContact contact)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        if (_settings.EnableEmail && !string.IsNullOrWhiteSpace(contact.Email))
        {
            _context.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                PatientId = patientId,
                AppointmentId = appointmentId,
                Type = type,
                Channel = NotificationChannel.Email,
                Message = message,
                Status = NotificationStatus.Pending,
                ScheduledAt = scheduledAtUtc,
                CreatedAt = nowUtc
            });
        }

        if (_settings.EnableSms && !string.IsNullOrWhiteSpace(contact.PhoneNumber))
        {
            _context.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                PatientId = patientId,
                AppointmentId = appointmentId,
                Type = type,
                Channel = NotificationChannel.Sms,
                Message = message,
                Status = NotificationStatus.Pending,
                ScheduledAt = scheduledAtUtc,
                CreatedAt = nowUtc
            });
        }
    }

    private async Task<NotificationDispatchSummaryDto> DispatchBatchAsync(
        List<Notification> dueNotifications,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var summary = new NotificationDispatchSummaryDto
        {
            ProcessedCount = dueNotifications.Count
        };

        if (dueNotifications.Count == 0)
        {
            return summary;
        }

        var contactCache = new Dictionary<Guid, PatientContact>();

        foreach (var notification in dueNotifications)
        {
            // Do not send reminders for appointments that are no longer Confirmed.
            if (notification.Type == NotificationType.Reminder24Hour &&
                notification.Appointment.Status != AppointmentStatus.Confirmed)
            {
                notification.Status = NotificationStatus.Cancelled;
                summary.CancelledCount++;
                continue;
            }

            if (!contactCache.TryGetValue(notification.PatientId, out var contact))
            {
                contact = await ResolvePatientContactAsync(notification.PatientId, cancellationToken);
                contactCache[notification.PatientId] = contact;
            }

            var sent = notification.Channel switch
            {
                NotificationChannel.Email when !string.IsNullOrWhiteSpace(contact.Email) =>
                    await _emailSender.SendEmailAsync(
                        contact.Email,
                        GetEmailSubject(notification.Type),
                        notification.Message,
                        cancellationToken),

                NotificationChannel.Sms when !string.IsNullOrWhiteSpace(contact.PhoneNumber) =>
                    await _smsSender.SendSmsAsync(
                        contact.PhoneNumber,
                        notification.Message,
                        cancellationToken),

                _ => false
            };

            if (sent)
            {
                notification.Status = NotificationStatus.Sent;
                notification.SentAt = nowUtc;
                summary.SentCount++;
            }
            else
            {
                notification.Status = NotificationStatus.Failed;
                summary.FailedCount++;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return summary;
    }

    private async Task<PatientContact> ResolvePatientContactAsync(
        Guid patientId,
        CancellationToken cancellationToken)
    {
        var patient = await _context.Patients
            .AsNoTracking()
            .Where(p => p.Id == patientId)
            .Select(p => new
            {
                Email = p.User != null ? p.User.Email : null,
                PhoneNumber = p.PhoneNumber ?? (p.User != null ? p.User.PhoneNumber : null)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (patient is null)
        {
            return new PatientContact(null, null);
        }

        var email = patient.Email;
        var phone = patient.PhoneNumber;

        // If this is a dependent without a User account, fall back to guardian contact info.
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone))
        {
            var guardian = await _context.Dependents
                .AsNoTracking()
                .Where(d => d.DependentPatientId == patientId)
                .Select(d => new
                {
                    Email = d.GuardianPatient.User != null ? d.GuardianPatient.User.Email : null,
                    PhoneNumber = d.GuardianPatient.PhoneNumber ??
                                  (d.GuardianPatient.User != null ? d.GuardianPatient.User.PhoneNumber : null)
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (guardian is not null)
            {
                email ??= guardian.Email;
                phone ??= guardian.PhoneNumber;
            }
        }

        return new PatientContact(email, phone);
    }

    private static string GetEmailSubject(NotificationType type) =>
        type switch
        {
            NotificationType.BookingConfirmation => "Clinic Appointment Confirmation",
            NotificationType.Cancellation => "Clinic Appointment Cancelled",
            NotificationType.Reschedule => "Clinic Appointment Rescheduled",
            NotificationType.Reminder24Hour => "Clinic Appointment Reminder (24 Hours)",
            NotificationType.DoctorDayOff => "Clinic Schedule Update",
            _ => "Clinic Notification"
        };

    private static NotificationResponseDto MapToDto(Notification n) =>
        new()
        {
            NotificationId = n.Id,
            PatientId = n.PatientId,
            AppointmentId = n.AppointmentId,
            Type = n.Type,
            Channel = n.Channel,
            Message = n.Message,
            Status = n.Status,
            ScheduledAtUtc = n.ScheduledAt,
            SentAtUtc = n.SentAt,
            CreatedAtUtc = n.CreatedAt
        };

    private sealed record PatientContact(string? Email, string? PhoneNumber);
}
