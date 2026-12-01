using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Authorization.Handlers;
using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.DTOs.VisitNotes;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

/// <summary>
/// Manages private medical visit notes. Strictly enforces BR-11:
/// only the treating Doctor and the Patient may read notes; Receptionists and Admins are denied.
/// </summary>
[ApiController]
[Route("api/visit-notes")]
public class VisitNotesController : ControllerBase
{
    private readonly IVisitNoteService _visitNoteService;
    private readonly IAuthorizationService _authorizationService;

    public VisitNotesController(
        IVisitNoteService visitNoteService,
        IAuthorizationService authorizationService)
    {
        _visitNoteService = visitNoteService;
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Lists visit notes belonging to the authenticated Doctor or Patient.
    /// Receptionists and Admins are denied.
    /// </summary>
    [HttpGet("me")]
    [Authorize(Policy = AuthorizationPolicies.CanReadVisitNotes)]
    [ProducesResponseType(typeof(IReadOnlyList<VisitNoteResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMyVisitNotes(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        if (userId is null || role is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _visitNoteService.GetMyVisitNotesAsync(
            userId.Value,
            role.Value,
            cancellationToken);

        return this.ToActionResult(result);
    }

    /// <summary>
    /// Reads a visit note by its ID (treating Doctor or owning Patient only).
    /// </summary>
    [HttpGet("{visitNoteId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanReadVisitNotes)]
    [ProducesResponseType(typeof(VisitNoteResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid visitNoteId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        if (userId is null || role is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            new VisitNoteResource(VisitNoteId: visitNoteId),
            new VisitNoteAccessRequirement(VisitNoteAccessMode.Read));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        var result = await _visitNoteService.GetVisitNoteByIdAsync(
            userId.Value,
            role.Value,
            visitNoteId,
            cancellationToken);

        return this.ToActionResult(result);
    }

    /// <summary>
    /// Reads a visit note by its parent Appointment ID (treating Doctor or owning Patient only).
    /// </summary>
    [HttpGet("by-appointment/{appointmentId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanReadVisitNotes)]
    [ProducesResponseType(typeof(VisitNoteResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByAppointmentId(Guid appointmentId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        if (userId is null || role is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            new VisitNoteResource(AppointmentId: appointmentId),
            new VisitNoteAccessRequirement(VisitNoteAccessMode.Read));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        var result = await _visitNoteService.GetVisitNoteByAppointmentIdAsync(
            userId.Value,
            role.Value,
            appointmentId,
            cancellationToken);

        return this.ToActionResult(result);
    }

    /// <summary>
    /// Creates a visit note for a completed appointment (treating Doctor only).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.CanWriteVisitNotes)]
    [ProducesResponseType(typeof(VisitNoteResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateVisitNoteRequestDto request,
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
            new VisitNoteResource(AppointmentId: request.AppointmentId),
            new VisitNoteAccessRequirement(VisitNoteAccessMode.Write));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        var result = await _visitNoteService.CreateVisitNoteAsync(
            userId.Value,
            role.Value,
            request,
            cancellationToken);

        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return CreatedAtAction(
            nameof(GetById),
            new { visitNoteId = result.Data!.VisitNoteId },
            result.Data);
    }

    /// <summary>
    /// Updates an existing visit note (treating Doctor only).
    /// </summary>
    [HttpPut("{visitNoteId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanWriteVisitNotes)]
    [ProducesResponseType(typeof(VisitNoteResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid visitNoteId,
        [FromBody] UpdateVisitNoteRequestDto request,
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
            new VisitNoteResource(VisitNoteId: visitNoteId),
            new VisitNoteAccessRequirement(VisitNoteAccessMode.Write));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        var result = await _visitNoteService.UpdateVisitNoteAsync(
            userId.Value,
            role.Value,
            visitNoteId,
            request,
            cancellationToken);

        return this.ToActionResult(result);
    }
}
