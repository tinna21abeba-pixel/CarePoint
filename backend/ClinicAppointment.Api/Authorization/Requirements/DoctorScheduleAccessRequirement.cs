using Microsoft.AspNetCore.Authorization;

namespace ClinicAppointment.Api.Authorization.Requirements;

/// <summary>
/// Authorizes viewing or managing a doctor's weekly schedule and days off (identified by DoctorId).
/// Admins may access all doctors' schedules; Doctors may access only their own.
/// </summary>
public sealed class DoctorScheduleAccessRequirement : IAuthorizationRequirement
{
}
