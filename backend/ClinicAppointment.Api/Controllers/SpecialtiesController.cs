using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.DTOs.Specialties;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

/// <summary>
/// Manages clinic medical specialties. Only Admins can create, update, deactivate, or delete specialties.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SpecialtiesController : ControllerBase
{
    private readonly ISpecialtyService _specialtyService;

    public SpecialtiesController(ISpecialtyService specialtyService)
    {
        _specialtyService = specialtyService;
    }

    /// <summary>
    /// Lists specialties. Non-admins always receive only active specialties.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<SpecialtyResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSpecialties(
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var allowInactive = includeInactive && User.IsInUserRole(UserRole.Admin);
        var result = await _specialtyService.GetSpecialtiesAsync(allowInactive, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Returns a single specialty by ID.
    /// </summary>
    [HttpGet("{specialtyId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SpecialtyResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSpecialtyById(
        Guid specialtyId,
        CancellationToken cancellationToken)
    {
        var result = await _specialtyService.GetSpecialtyByIdAsync(specialtyId, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Creates a new medical specialty (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.CanManageSpecialties)]
    [ProducesResponseType(typeof(SpecialtyResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateSpecialty(
        [FromBody] CreateSpecialtyRequestDto request,
        CancellationToken cancellationToken)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _specialtyService.CreateSpecialtyAsync(adminUserId.Value, request, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return CreatedAtAction(
            nameof(GetSpecialtyById),
            new { specialtyId = result.Data!.SpecialtyId },
            result.Data);
    }

    /// <summary>
    /// Updates an existing specialty (Admin only).
    /// </summary>
    [HttpPut("{specialtyId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanManageSpecialties)]
    [ProducesResponseType(typeof(SpecialtyResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateSpecialty(
        Guid specialtyId,
        [FromBody] UpdateSpecialtyRequestDto request,
        CancellationToken cancellationToken)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _specialtyService.UpdateSpecialtyAsync(
            adminUserId.Value,
            specialtyId,
            request,
            cancellationToken);

        return this.ToActionResult(result);
    }

    /// <summary>
    /// Deactivates a specialty (Admin only), preserving existing doctor assignments.
    /// </summary>
    [HttpPatch("{specialtyId:guid}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.CanManageSpecialties)]
    [ProducesResponseType(typeof(SpecialtyResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateSpecialty(
        Guid specialtyId,
        CancellationToken cancellationToken)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _specialtyService.DeactivateSpecialtyAsync(
            adminUserId.Value,
            specialtyId,
            cancellationToken);

        return this.ToActionResult(result);
    }

    /// <summary>
    /// Deletes an unused specialty, or deactivates it automatically if doctors already reference it (Admin only).
    /// </summary>
    [HttpDelete("{specialtyId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanManageSpecialties)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSpecialty(
        Guid specialtyId,
        CancellationToken cancellationToken)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _specialtyService.DeleteOrDeactivateSpecialtyAsync(
            adminUserId.Value,
            specialtyId,
            cancellationToken);

        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return Ok(new { message = result.Data });
    }
}
