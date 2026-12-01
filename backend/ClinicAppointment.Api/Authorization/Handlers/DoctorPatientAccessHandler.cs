using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Authorization.Handlers;

/// <summary>
/// Allows a Doctor to view only patients who currently have or previously had an appointment with them.
/// </summary>
public class DoctorPatientAccessHandler : AuthorizationHandler<DoctorPatientAccessRequirement, Guid>
{
    private readonly ApplicationDbContext _context;

    public DoctorPatientAccessHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DoctorPatientAccessRequirement requirement,
        Guid targetPatientId)
    {
        var userId = context.User.GetUserId();
        if (userId is null || context.User.GetUserRole() != UserRole.Doctor)
        {
            return;
        }

        var hasAppointmentWithPatient = await _context.Appointments
            .AsNoTracking()
            .AnyAsync(a =>
                a.PatientId == targetPatientId &&
                a.Doctor.UserId == userId.Value &&
                a.Doctor.User.IsActive);

        if (hasAppointmentWithPatient)
        {
            context.Succeed(requirement);
        }
    }
}
