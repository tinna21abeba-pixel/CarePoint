using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Authorization.Handlers;

/// <summary>
/// Resource descriptor for checking access to a visit note or its parent appointment.
/// </summary>
public sealed record VisitNoteResource(Guid? VisitNoteId = null, Guid? AppointmentId = null);

/// <summary>
/// Enforces visit note confidentiality (BR-11):
/// - Receptionist and Admin are ALWAYS denied.
/// - Only the treating Doctor may write visit notes for their own appointments.
/// - Only the treating Doctor or the Patient themselves may read a visit note.
/// </summary>
public class VisitNoteAccessHandler : AuthorizationHandler<VisitNoteAccessRequirement, VisitNoteResource>
{
    private readonly ApplicationDbContext _context;

    public VisitNoteAccessHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        VisitNoteAccessRequirement requirement,
        VisitNoteResource resource)
    {
        var userId = context.User.GetUserId();
        var role = context.User.GetUserRole();
        if (userId is null || role is null)
        {
            return;
        }

        // Strict business rule: Receptionist and Admin can NEVER read or write visit notes.
        if (role is UserRole.Receptionist or UserRole.Admin)
        {
            context.Fail();
            return;
        }

        var isActiveUser = await _context.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId.Value && u.IsActive);

        if (!isActiveUser)
        {
            return;
        }

        if (requirement.Mode == VisitNoteAccessMode.Write)
        {
            if (role != UserRole.Doctor)
            {
                context.Fail();
                return;
            }

            if (await IsTreatingDoctorAsync(userId.Value, resource))
            {
                context.Succeed(requirement);
            }

            return;
        }

        // Read mode: treating Doctor OR the Patient themselves
        if (role == UserRole.Doctor && await IsTreatingDoctorAsync(userId.Value, resource))
        {
            context.Succeed(requirement);
            return;
        }

        if (role == UserRole.Patient && await IsOwningPatientAsync(userId.Value, resource))
        {
            context.Succeed(requirement);
        }
    }

    private async Task<bool> IsTreatingDoctorAsync(Guid userId, VisitNoteResource resource)
    {
        if (resource.VisitNoteId.HasValue)
        {
            return await _context.VisitNotes
                .AsNoTracking()
                .AnyAsync(vn => vn.Id == resource.VisitNoteId.Value && vn.Doctor.UserId == userId);
        }

        if (resource.AppointmentId.HasValue)
        {
            return await _context.Appointments
                .AsNoTracking()
                .AnyAsync(a => a.Id == resource.AppointmentId.Value && a.Doctor.UserId == userId);
        }

        return false;
    }

    private async Task<bool> IsOwningPatientAsync(Guid userId, VisitNoteResource resource)
    {
        if (resource.VisitNoteId.HasValue)
        {
            return await _context.VisitNotes
                .AsNoTracking()
                .AnyAsync(vn => vn.Id == resource.VisitNoteId.Value && vn.Patient.UserId == userId);
        }

        if (resource.AppointmentId.HasValue)
        {
            return await _context.Appointments
                .AsNoTracking()
                .AnyAsync(a => a.Id == resource.AppointmentId.Value && a.Patient.UserId == userId);
        }

        return false;
    }
}
