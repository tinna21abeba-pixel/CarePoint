using Microsoft.AspNetCore.Authorization;

namespace ClinicAppointment.Api.Authorization.Requirements;

public enum VisitNoteAccessMode
{
    Read,
    Write
}

/// <summary>
/// Enforces strict privacy rules on visit notes:
/// - Receptionist and Admin are ALWAYS denied.
/// - Read: only the treating Doctor or the Patient themselves.
/// - Write: only the treating Doctor for their own appointment.
/// </summary>
public sealed class VisitNoteAccessRequirement : IAuthorizationRequirement
{
    public VisitNoteAccessRequirement(VisitNoteAccessMode mode)
    {
        Mode = mode;
    }

    public VisitNoteAccessMode Mode { get; }
}
