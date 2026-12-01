using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Authorization.Handlers;

/// <summary>
/// Enforces appointment access rules for Patients (own/dependents), Doctors (assigned visits),
/// Receptionists, and Admins.
/// </summary>
public class AppointmentAccessHandler : AuthorizationHandler<AppointmentAccessRequirement, Guid>
{
    private readonly ApplicationDbContext _context;

    public AppointmentAccessHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AppointmentAccessRequirement requirement,
        Guid appointmentId)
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

        if (role is UserRole.Receptionist or UserRole.Admin)
        {
            context.Succeed(requirement);
            return;
        }

        if (role == UserRole.Doctor && requirement.Mode == AppointmentAccessMode.View)
        {
            var isDoctorAppointment = await _context.Appointments
                .AsNoTracking()
                .AnyAsync(a => a.Id == appointmentId && a.Doctor.UserId == userId.Value);

            if (isDoctorAppointment)
            {
                context.Succeed(requirement);
            }

            return;
        }

        if (role == UserRole.Patient)
        {
            var isOwnOrDependentAppointment = await _context.Appointments
                .AsNoTracking()
                .AnyAsync(a =>
                    a.Id == appointmentId &&
                    (a.Patient.UserId == userId.Value ||
                     _context.Dependents.Any(d =>
                         d.DependentPatientId == a.PatientId &&
                         d.GuardianPatient.UserId == userId.Value)));

            if (isOwnOrDependentAppointment)
            {
                context.Succeed(requirement);
            }
        }
    }
}
