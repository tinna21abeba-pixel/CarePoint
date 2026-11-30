namespace ClinicAppointment.Api.Models.Enums;

/// <summary>
/// Represents the lifecycle states of a clinic appointment.
/// </summary>
public enum AppointmentStatus
{
    Confirmed = 0,
    CheckedIn = 1,
    Completed = 2,
    Cancelled = 3,
    NoShow = 4
}
