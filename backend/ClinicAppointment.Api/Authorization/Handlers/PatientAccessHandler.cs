using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Authorization.Handlers;

/// <summary>
/// Enforces ownership and guardian-dependent rules when accessing or booking for a PatientId.
/// </summary>
public class PatientAccessHandler : AuthorizationHandler<PatientAccessRequirement, Guid>
{
    private readonly ApplicationDbContext _context;

    public PatientAccessHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PatientAccessRequirement requirement,
        Guid targetPatientId)
    {
        var userId = context.User.GetUserId();
        var role = context.User.GetUserRole();
        if (userId is null || role is null)
        {
            return;
        }

        var isActiveUser = await _context.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId.Value && u.IsActive);

        if (!isActiveUser)
        {
            return;
        }

        if (requirement.AllowStaff && role is UserRole.Receptionist or UserRole.Admin)
        {
            context.Succeed(requirement);
            return;
        }

        if (role != UserRole.Patient)
        {
            return;
        }

        var isOwnPatientProfile = await _context.Patients
            .AsNoTracking()
            .AnyAsync(p => p.Id == targetPatientId && p.UserId == userId.Value);

        if (isOwnPatientProfile)
        {
            context.Succeed(requirement);
            return;
        }

        if (requirement.AllowDependent)
        {
            var isGuardianOfPatient = await _context.Dependents
                .AsNoTracking()
                .AnyAsync(d =>
                    d.DependentPatientId == targetPatientId &&
                    d.GuardianPatient.UserId == userId.Value);

            if (isGuardianOfPatient)
            {
                context.Succeed(requirement);
            }
        }
    }
}
