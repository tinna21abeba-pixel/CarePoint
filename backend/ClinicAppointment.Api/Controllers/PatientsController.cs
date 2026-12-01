using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.DTOs.Patients;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

/// <summary>
/// Manages patient profiles, walk-in registrations, dependents, and visit history.
/// Self-registration is exposed via POST /api/auth/register.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class PatientsController : ControllerBase
{
    private readonly IPatientService _patientService;
    private readonly IAuthorizationService _authorizationService;

    public PatientsController(
        IPatientService patientService,
        IAuthorizationService authorizationService)
    {
        _patientService = patientService;
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Returns the currently logged-in patient's profile.
    /// </summary>
    [HttpGet("me")]
    [Authorize(Policy = AuthorizationPolicies.PatientOnly)]
    [ProducesResponseType(typeof(PatientProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOwnProfile(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _patientService.GetOwnProfileAsync(userId.Value, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Updates the currently logged-in patient's profile.
    /// </summary>
    [HttpPut("me")]
    [Authorize(Policy = AuthorizationPolicies.PatientOnly)]
    [ProducesResponseType(typeof(PatientProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateOwnProfile(
        [FromBody] UpdatePatientProfileRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _patientService.UpdateOwnProfileAsync(userId.Value, request, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Registers a walk-in patient without creating a login account (Receptionist only).
    /// </summary>
    [HttpPost("walk-in")]
    [Authorize(Policy = AuthorizationPolicies.CanRegisterWalkInPatients)]
    [ProducesResponseType(typeof(PatientProfileResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RegisterWalkIn(
        [FromBody] RegisterWalkInPatientRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _patientService.RegisterWalkInPatientAsync(userId.Value, request, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return CreatedAtAction(
            nameof(GetPatientById),
            new { patientId = result.Data!.PatientId },
            result.Data);
    }

    /// <summary>
    /// Views a patient's details. Enforces ownership for Patients, appointment history for Doctors,
    /// and clinic staff access for Receptionists and Admins.
    /// </summary>
    [HttpGet("{patientId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(PatientProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPatientById(Guid patientId, CancellationToken cancellationToken)
    {
        if (!await CanAccessPatientAsync(patientId))
        {
            return Forbid();
        }

        var result = await _patientService.GetPatientByIdAsync(patientId, User.GetUserId(), cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Lists all dependents managed by the logged-in patient.
    /// </summary>
    [HttpGet("me/dependents")]
    [Authorize(Policy = AuthorizationPolicies.PatientOnly)]
    [ProducesResponseType(typeof(IReadOnlyList<DependentResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetDependents(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _patientService.GetDependentsAsync(userId.Value, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Adds a dependent under the logged-in patient.
    /// </summary>
    [HttpPost("me/dependents")]
    [Authorize(Policy = AuthorizationPolicies.PatientOnly)]
    [ProducesResponseType(typeof(DependentResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AddDependent(
        [FromBody] CreateDependentRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _patientService.AddDependentAsync(userId.Value, request, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return CreatedAtAction(nameof(GetDependents), result.Data);
    }

    /// <summary>
    /// Updates a dependent managed by the logged-in patient.
    /// </summary>
    [HttpPut("me/dependents/{dependentId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.PatientOnly)]
    [ProducesResponseType(typeof(DependentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDependent(
        Guid dependentId,
        [FromBody] UpdateDependentRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _patientService.UpdateDependentAsync(
            userId.Value,
            dependentId,
            request,
            cancellationToken);

        return ToActionResult(result);
    }

    /// <summary>
    /// Unlinks a dependent from the logged-in guardian while preserving historical patient records.
    /// </summary>
    [HttpDelete("me/dependents/{dependentId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.PatientOnly)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveDependent(Guid dependentId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _patientService.RemoveDependentAsync(userId.Value, dependentId, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return Ok(new { message = "Dependent removed successfully." });
    }

    /// <summary>
    /// Returns the logged-in patient's visit history including visit summaries.
    /// </summary>
    [HttpGet("me/visit-history")]
    [Authorize(Policy = AuthorizationPolicies.PatientOnly)]
    [ProducesResponseType(typeof(IReadOnlyList<PatientVisitHistoryItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetOwnVisitHistory(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _patientService.GetOwnVisitHistoryAsync(userId.Value, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>
    /// Returns a patient's visit history. Receptionists and Admins do not receive private visit summaries.
    /// </summary>
    [HttpGet("{patientId:guid}/visit-history")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<PatientVisitHistoryItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPatientVisitHistory(Guid patientId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        if (userId is null || role is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        if (!await CanAccessPatientAsync(patientId))
        {
            return Forbid();
        }

        var result = await _patientService.GetPatientVisitHistoryAsync(
            patientId,
            userId.Value,
            role.Value,
            cancellationToken);

        return ToActionResult(result);
    }

    private async Task<bool> CanAccessPatientAsync(Guid patientId)
    {
        if (User.IsInUserRole(UserRole.Doctor))
        {
            var doctorResult = await _authorizationService.AuthorizeAsync(
                User,
                patientId,
                new DoctorPatientAccessRequirement());

            return doctorResult.Succeeded;
        }

        var patientOrStaffResult = await _authorizationService.AuthorizeAsync(
            User,
            patientId,
            new PatientAccessRequirement(allowDependent: true, allowStaff: true));

        return patientOrStaffResult.Succeeded;
    }

    private IActionResult ToActionResult<T>(ServiceResult<T> result)
    {
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return StatusCode(result.StatusCode, result.Data);
    }
}
