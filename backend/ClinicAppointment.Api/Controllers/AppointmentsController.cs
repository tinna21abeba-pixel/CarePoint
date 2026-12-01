using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.DTOs.Appointments;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

/// <summary>
/// Manages appointment booking, viewing, cancellation, rescheduling, and visit lifecycle transitions.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IAuthorizationService _authorizationService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IAuthorizationService authorizationService)
    {
        _appointmentService = appointmentService;
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Books a new appointment (Patient for self/dependents, Receptionist/Admin for any patient,
    /// or Doctor for a follow-up with their own patient).
    /// </summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> BookAppointment(
        [FromBody] CreateAppointmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        if (userId is null || role is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        if (!await CanBookAsync(role.Value, request))
        {
            return Forbid();
        }

        var result = await _appointmentService.BookAppointmentAsync(
            userId.Value,
            role.Value,
            request,
            cancellationToken);

        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return CreatedAtAction(
            nameof(GetAppointmentById),
            new { appointmentId = result.Data!.AppointmentId },
            result.Data);
    }

    /// <summary>
    /// Lists appointments scoped to the authenticated user's role.
    /// </summary>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<AppointmentResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAppointments(
        [FromQuery] AppointmentStatus? status = null,
        [FromQuery] Guid? doctorId = null,
        [FromQuery] Guid? patientId = null,
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        if (userId is null || role is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        if (patientId.HasValue && role == UserRole.Patient)
        {
            var canViewPatient = await _authorizationService.AuthorizeAsync(
                User,
                patientId.Value,
                new PatientAccessRequirement(allowDependent: true, allowStaff: false));

            if (!canViewPatient.Succeeded)
            {
                return Forbid();
            }
        }

        var result = await _appointmentService.GetAppointmentsAsync(
            userId.Value,
            role.Value,
            status,
            doctorId,
            patientId,
            fromUtc,
            toUtc,
            cancellationToken);

        return this.ToActionResult(result);
    }

    /// <summary>
    /// Views a single appointment by ID with role and ownership checks.
    /// </summary>
    [HttpGet("{appointmentId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAppointmentById(
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            appointmentId,
            new AppointmentAccessRequirement(AppointmentAccessMode.View));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        var result = await _appointmentService.GetAppointmentByIdAsync(appointmentId, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Cancels a Confirmed appointment. Enforces the 2-hour cutoff for Patients and requires a reason + notification for Doctors.
    /// </summary>
    [HttpPost("{appointmentId:guid}/cancel")]
    [Authorize]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelAppointment(
        Guid appointmentId,
        [FromBody] CancelAppointmentRequestDto? request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        if (userId is null || role is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            appointmentId,
            new AppointmentAccessRequirement(AppointmentAccessMode.Manage));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        var result = await _appointmentService.CancelAppointmentAsync(
            userId.Value,
            role.Value,
            appointmentId,
            request ?? new CancelAppointmentRequestDto(),
            cancellationToken);

        return this.ToActionResult(result);
    }

    /// <summary>
    /// Reschedules a Confirmed appointment by cancelling the old one and creating a linked new appointment.
    /// </summary>
    [HttpPost("{appointmentId:guid}/reschedule")]
    [Authorize(Policy = AuthorizationPolicies.CanManageAppointments)]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RescheduleAppointment(
        Guid appointmentId,
        [FromBody] RescheduleAppointmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        if (userId is null || role is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            appointmentId,
            new AppointmentAccessRequirement(AppointmentAccessMode.Manage));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        var result = await _appointmentService.RescheduleAppointmentAsync(
            userId.Value,
            role.Value,
            appointmentId,
            request,
            cancellationToken);

        return this.ToActionResult(result);
    }

    /// <summary>
    /// Checks in a patient upon arrival (Receptionist only: Confirmed -> CheckedIn).
    /// </summary>
    [HttpPost("{appointmentId:guid}/check-in")]
    [Authorize(Policy = AuthorizationPolicies.CanCheckInPatients)]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CheckIn(Guid appointmentId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _appointmentService.CheckInAsync(userId.Value, appointmentId, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Marks a checked-in appointment as Completed (assigned Doctor only: CheckedIn -> Completed).
    /// </summary>
    [HttpPost("{appointmentId:guid}/complete")]
    [Authorize(Policy = AuthorizationPolicies.DoctorOnly)]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Complete(Guid appointmentId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _appointmentService.CompleteAsync(userId.Value, appointmentId, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Marks a confirmed appointment as NoShow (assigned Doctor only: Confirmed -> NoShow).
    /// </summary>
    [HttpPost("{appointmentId:guid}/no-show")]
    [Authorize(Policy = AuthorizationPolicies.DoctorOnly)]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkNoShow(Guid appointmentId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _appointmentService.MarkNoShowAsync(userId.Value, appointmentId, cancellationToken);
        return this.ToActionResult(result);
    }

    private async Task<bool> CanBookAsync(UserRole callerRole, CreateAppointmentRequestDto request)
    {
        if (callerRole is UserRole.Receptionist or UserRole.Admin)
        {
            return true;
        }

        if (callerRole == UserRole.Patient)
        {
            if (!request.PatientId.HasValue)
            {
                return true;
            }

            var patientAuth = await _authorizationService.AuthorizeAsync(
                User,
                request.PatientId.Value,
                new PatientAccessRequirement(allowDependent: true, allowStaff: false));

            return patientAuth.Succeeded;
        }

        if (callerRole == UserRole.Doctor)
        {
            // Doctor follow-up: must book under their own DoctorId and for a patient who has/had an appointment with them.
            var doctorAuth = await _authorizationService.AuthorizeAsync(
                User,
                request.DoctorId,
                new DoctorScheduleAccessRequirement());

            if (!doctorAuth.Succeeded || !request.PatientId.HasValue)
            {
                return false;
            }

            var patientHistoryAuth = await _authorizationService.AuthorizeAsync(
                User,
                request.PatientId.Value,
                new DoctorPatientAccessRequirement());

            return patientHistoryAuth.Succeeded;
        }

        return false;
    }
}
