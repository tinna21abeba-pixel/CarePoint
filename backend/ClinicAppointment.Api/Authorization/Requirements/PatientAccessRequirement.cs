using Microsoft.AspNetCore.Authorization;

namespace ClinicAppointment.Api.Authorization.Requirements;

/// <summary>
/// Authorizes access to a specific patient resource (identified by PatientId).
/// Supports self-only profile access as well as dependent and staff access where allowed.
/// </summary>
public sealed class PatientAccessRequirement : IAuthorizationRequirement
{
    public PatientAccessRequirement(bool allowDependent = false, bool allowStaff = false)
    {
        AllowDependent = allowDependent;
        AllowStaff = allowStaff;
    }

    public bool AllowDependent { get; }
    public bool AllowStaff { get; }
}
