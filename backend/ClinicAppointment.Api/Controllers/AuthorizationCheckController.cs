using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Authorization.Handlers;
using ClinicAppointment.Api.Authorization.Requirements;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

/// <summary>
/// Lightweight endpoints for verifying role-based and resource-based authorization rules
/// before full feature controllers are implemented in subsequent phases.
/// </summary>
[ApiController]
[Route("api/authorization-check")]
public class AuthorizationCheckController : ControllerBase
{
    private readonly IAuthorizationService _authorizationService;

    public AuthorizationCheckController(IAuthorizationService authorizationService)
    {
        _authorizationService = authorizationService;
    }

    [HttpGet("patient/profile/{patientId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.PatientOnly)]
    public async Task<IActionResult> CheckOwnPatientProfile(Guid patientId)
    {
        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            patientId,
            new PatientAccessRequirement(allowDependent: false, allowStaff: false));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        return Ok(new { message = "Authorized to access own patient profile.", patientId });
    }

    [HttpGet("patient/appointments/{patientId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanManageAppointments)]
    public async Task<IActionResult> CheckPatientAppointments(Guid patientId)
    {
        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            patientId,
            new PatientAccessRequirement(allowDependent: true, allowStaff: true));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        return Ok(new { message = "Authorized to view appointments for this patient.", patientId });
    }

    [HttpPost("patient/appointments/book/{patientId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanManageAppointments)]
    public async Task<IActionResult> CheckBookAppointment(Guid patientId)
    {
        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            patientId,
            new PatientAccessRequirement(allowDependent: true, allowStaff: true));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        return Ok(new { message = "Authorized to book appointment for this patient.", patientId });
    }

    [HttpGet("doctor/schedule/{doctorId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanAccessDoctorSchedule)]
    public async Task<IActionResult> CheckViewDoctorSchedule(Guid doctorId)
    {
        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            doctorId,
            new DoctorScheduleAccessRequirement());

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        return Ok(new { message = "Authorized to access doctor schedule.", doctorId });
    }

    [HttpPut("doctor/schedule/{doctorId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanAccessDoctorSchedule)]
    public async Task<IActionResult> CheckManageDoctorSchedule(Guid doctorId)
    {
        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            doctorId,
            new DoctorScheduleAccessRequirement());

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        return Ok(new { message = "Authorized to manage doctor schedule.", doctorId });
    }

    [HttpGet("doctor/patients/{patientId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanViewDoctorPatients)]
    public async Task<IActionResult> CheckDoctorViewPatient(Guid patientId)
    {
        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            patientId,
            new DoctorPatientAccessRequirement());

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        return Ok(new { message = "Authorized to view assigned patient.", patientId });
    }

    [HttpGet("visit-notes/{visitNoteId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanReadVisitNotes)]
    public async Task<IActionResult> CheckReadVisitNote(Guid visitNoteId)
    {
        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            new VisitNoteResource(VisitNoteId: visitNoteId),
            new VisitNoteAccessRequirement(VisitNoteAccessMode.Read));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        return Ok(new { message = "Authorized to read visit note.", visitNoteId });
    }

    [HttpPost("doctor/visit-notes/{appointmentId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanWriteVisitNotes)]
    public async Task<IActionResult> CheckWriteVisitNote(Guid appointmentId)
    {
        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            new VisitNoteResource(AppointmentId: appointmentId),
            new VisitNoteAccessRequirement(VisitNoteAccessMode.Write));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        return Ok(new { message = "Authorized to write visit note for appointment.", appointmentId });
    }

    [HttpPost("receptionist/walk-in")]
    [Authorize(Policy = AuthorizationPolicies.CanRegisterWalkInPatients)]
    public IActionResult CheckRegisterWalkIn()
    {
        return Ok(new { message = "Authorized to register walk-in patients." });
    }

    [HttpPost("receptionist/check-in")]
    [Authorize(Policy = AuthorizationPolicies.CanCheckInPatients)]
    public IActionResult CheckInPatient()
    {
        return Ok(new { message = "Authorized to check in patients." });
    }

    [HttpPost("admin/doctors")]
    [Authorize(Policy = AuthorizationPolicies.CanManageDoctors)]
    public IActionResult CheckManageDoctors()
    {
        return Ok(new { message = "Authorized to manage doctors." });
    }

    [HttpPost("admin/specialties")]
    [Authorize(Policy = AuthorizationPolicies.CanManageSpecialties)]
    public IActionResult CheckManageSpecialties()
    {
        return Ok(new { message = "Authorized to manage specialties." });
    }

    [HttpPost("admin/staff")]
    [Authorize(Policy = AuthorizationPolicies.CanManageStaffAccounts)]
    public IActionResult CheckManageStaffAccounts()
    {
        return Ok(new { message = "Authorized to manage staff accounts." });
    }

    [HttpGet("admin/reports-and-audit-logs")]
    [Authorize(Policy = AuthorizationPolicies.CanViewReportsAndAuditLogs)]
    public IActionResult CheckViewReportsAndAuditLogs()
    {
        return Ok(new { message = "Authorized to view reports and audit logs." });
    }
}
