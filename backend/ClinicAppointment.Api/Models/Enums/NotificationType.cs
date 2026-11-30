namespace ClinicAppointment.Api.Models.Enums;

/// <summary>
/// Categorizes the event that triggered a patient notification.
/// </summary>
public enum NotificationType
{
    BookingConfirmation = 0,
    Cancellation = 1,
    Reschedule = 2,
    Reminder24Hour = 3,
    DoctorDayOff = 4
}
