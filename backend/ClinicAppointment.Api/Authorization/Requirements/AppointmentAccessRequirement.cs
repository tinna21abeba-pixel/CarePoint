using Microsoft.AspNetCore.Authorization;

namespace ClinicAppointment.Api.Authorization.Requirements;

public enum AppointmentAccessMode
{
    View,
    Manage
}

/// <summary>
/// Authorizes viewing or managing a specific appointment (identified by AppointmentId).
/// </summary>
public sealed class AppointmentAccessRequirement : IAuthorizationRequirement
{
    public AppointmentAccessRequirement(AppointmentAccessMode mode)
    {
        Mode = mode;
    }

    public AppointmentAccessMode Mode { get; }
}
