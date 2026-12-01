using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.DTOs.Availability;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

/// <summary>
/// Exposes free-slot availability calculation for booking appointments.
/// </summary>
[ApiController]
[Route("api/doctors/{doctorId:guid}/available-slots")]
public class AvailabilityController : ControllerBase
{
    private readonly IAvailabilityService _availabilityService;
    private readonly IAuthorizationService _authorizationService;

    public AvailabilityController(
        IAvailabilityService availabilityService,
        IAuthorizationService authorizationService)
    {
        _availabilityService = availabilityService;
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Returns available appointment slots for the specified doctor and date.
    /// When patientId is supplied, validates caller permission and excludes slots overlapping that patient's existing bookings.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AvailableSlotsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailableSlots(
        Guid doctorId,
        [FromQuery] DateOnly date,
        [FromQuery] Guid? patientId = null,
        CancellationToken cancellationToken = default)
    {
        if (patientId.HasValue)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized(new { message = "Authentication is required when checking availability for a specific patient." });
            }

            var authResult = await _authorizationService.AuthorizeAsync(
                User,
                patientId.Value,
                new PatientAccessRequirement(allowDependent: true, allowStaff: true));

            if (!authResult.Succeeded)
            {
                return Forbid();
            }
        }

        var callerUserId = User.IsInUserRole(UserRole.Patient) ? User.GetUserId() : null;
        var result = await _availabilityService.GetAvailableSlotsAsync(
            doctorId,
            date,
            patientId,
            callerUserId,
            cancellationToken);

        return this.ToActionResult(result);
    }
}
