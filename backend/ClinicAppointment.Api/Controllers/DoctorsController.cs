using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.DTOs.Doctors;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

/// <summary>
/// Manages doctor profiles and supports searching by name, filtering by specialty, and viewing details.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DoctorsController : ControllerBase
{
    private readonly IDoctorService _doctorService;

    public DoctorsController(IDoctorService doctorService)
    {
        _doctorService = doctorService;
    }

    /// <summary>
    /// Searches doctors by name and/or filters by specialty.
    /// Non-admins always receive only active doctors.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<DoctorSummaryResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchDoctors(
        [FromQuery] string? name = null,
        [FromQuery] Guid? specialtyId = null,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var allowInactive = includeInactive && User.IsInUserRole(UserRole.Admin);
        var result = await _doctorService.SearchDoctorsAsync(
            name,
            specialtyId,
            allowInactive,
            cancellationToken);

        return this.ToActionResult(result);
    }

    /// <summary>
    /// Returns detailed information for a specific doctor.
    /// </summary>
    [HttpGet("{doctorId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(DoctorDetailResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDoctorById(
        Guid doctorId,
        CancellationToken cancellationToken)
    {
        var result = await _doctorService.GetDoctorByIdAsync(
            doctorId,
            User.GetUserId(),
            User.GetUserRole(),
            cancellationToken);

        return this.ToActionResult(result);
    }

    /// <summary>
    /// Creates a new doctor user account and profile (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.CanManageDoctors)]
    [ProducesResponseType(typeof(DoctorDetailResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateDoctor(
        [FromBody] CreateDoctorRequestDto request,
        CancellationToken cancellationToken)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _doctorService.CreateDoctorAsync(adminUserId.Value, request, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return CreatedAtAction(
            nameof(GetDoctorById),
            new { doctorId = result.Data!.DoctorId },
            result.Data);
    }

    /// <summary>
    /// Updates a doctor's profile. Admins can update any doctor; Doctors can update only their own profile details.
    /// </summary>
    [HttpPut("{doctorId:guid}")]
    [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.Doctor)}")]
    [ProducesResponseType(typeof(DoctorDetailResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDoctor(
        Guid doctorId,
        [FromBody] UpdateDoctorRequestDto request,
        CancellationToken cancellationToken)
    {
        var callerUserId = User.GetUserId();
        var callerRole = User.GetUserRole();
        if (callerUserId is null || callerRole is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _doctorService.UpdateDoctorAsync(
            callerUserId.Value,
            callerRole.Value,
            doctorId,
            request,
            cancellationToken);

        return this.ToActionResult(result);
    }
}
