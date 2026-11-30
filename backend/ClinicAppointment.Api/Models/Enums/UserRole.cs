namespace ClinicAppointment.Api.Models.Enums;

/// <summary>
/// Defines the authorization role assigned to a user account.
/// </summary>
public enum UserRole
{
    Patient = 0,
    Doctor = 1,
    Receptionist = 2,
    Admin = 3
}
