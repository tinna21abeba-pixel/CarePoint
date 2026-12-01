using Microsoft.AspNetCore.Authorization;

namespace ClinicAppointment.Api.Authorization.Requirements;

/// <summary>
/// Authorizes a Doctor to view clinical details only for patients who have or had appointments with them.
/// </summary>
public sealed class DoctorPatientAccessRequirement : IAuthorizationRequirement
{
}
