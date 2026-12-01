using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Authorization.Handlers;

/// <summary>
/// Allows Admins to manage any doctor's schedule, while Doctors can only access/manage their own.
/// </summary>
public class DoctorScheduleAccessHandler : AuthorizationHandler<DoctorScheduleAccessRequirement, Guid>
{
    private readonly ApplicationDbContext _context;

    public DoctorScheduleAccessHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DoctorScheduleAccessRequirement requirement,
        Guid targetDoctorId)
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

        if (role == UserRole.Admin)
        {
            context.Succeed(requirement);
            return;
        }

        if (role == UserRole.Doctor)
        {
            var ownsDoctorProfile = await _context.Doctors
                .AsNoTracking()
                .AnyAsync(d => d.Id == targetDoctorId && d.UserId == userId.Value);

            if (ownsDoctorProfile)
            {
                context.Succeed(requirement);
            }
        }
    }
}
