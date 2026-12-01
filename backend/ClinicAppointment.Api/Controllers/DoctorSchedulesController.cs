using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.DTOs.Schedules;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

/// <summary>
/// Manages weekly working schedules, days off, and daily/weekly agendas for doctors.
/// Doctors can access and manage their own schedules; Admins can manage all doctors' schedules.
/// </summary>
[ApiController]
[Route("api/doctors")]
public class DoctorSchedulesController : ControllerBase
{
    private readonly IDoctorScheduleService _scheduleService;
    private readonly IAuthorizationService _authorizationService;

    public DoctorSchedulesController(
        IDoctorScheduleService scheduleService,
        IAuthorizationService authorizationService)
    {
        _scheduleService = scheduleService;
        _authorizationService = authorizationService;
    }

    [HttpGet("{doctorId:guid}/schedules")]
    [Authorize(Policy = AuthorizationPolicies.CanAccessDoctorSchedule)]
    [ProducesResponseType(typeof(IReadOnlyList<DoctorScheduleResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSchedules(
        Guid doctorId,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        if (!await CanAccessDoctorScheduleAsync(doctorId))
        {
            return Forbid();
        }

        var result = await _scheduleService.GetSchedulesAsync(doctorId, includeInactive, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("{doctorId:guid}/schedules")]
    [Authorize(Policy = AuthorizationPolicies.CanAccessDoctorSchedule)]
    [ProducesResponseType(typeof(DoctorScheduleResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateSchedule(
        Guid doctorId,
        [FromBody] UpsertDoctorScheduleRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        if (!await CanAccessDoctorScheduleAsync(doctorId))
        {
            return Forbid();
        }

        var result = await _scheduleService.CreateScheduleAsync(
            userId.Value,
            doctorId,
            request,
            cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpPut("{doctorId:guid}/schedules/{scheduleId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanAccessDoctorSchedule)]
    [ProducesResponseType(typeof(DoctorScheduleResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateSchedule(
        Guid doctorId,
        Guid scheduleId,
        [FromBody] UpsertDoctorScheduleRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        if (!await CanAccessDoctorScheduleAsync(doctorId))
        {
            return Forbid();
        }

        var result = await _scheduleService.UpdateScheduleAsync(
            userId.Value,
            doctorId,
            scheduleId,
            request,
            cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpDelete("{doctorId:guid}/schedules/{scheduleId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanAccessDoctorSchedule)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSchedule(
        Guid doctorId,
        Guid scheduleId,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        if (!await CanAccessDoctorScheduleAsync(doctorId))
        {
            return Forbid();
        }

        var result = await _scheduleService.DeleteScheduleAsync(
            userId.Value,
            doctorId,
            scheduleId,
            cancellationToken);

        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return Ok(new { message = "Schedule deleted successfully." });
    }

    [HttpGet("{doctorId:guid}/days-off")]
    [Authorize(Policy = AuthorizationPolicies.CanAccessDoctorSchedule)]
    [ProducesResponseType(typeof(IReadOnlyList<DoctorDayOffResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDaysOff(
        Guid doctorId,
        CancellationToken cancellationToken)
    {
        if (!await CanAccessDoctorScheduleAsync(doctorId))
        {
            return Forbid();
        }

        var result = await _scheduleService.GetDaysOffAsync(doctorId, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("{doctorId:guid}/days-off")]
    [Authorize(Policy = AuthorizationPolicies.CanAccessDoctorSchedule)]
    [ProducesResponseType(typeof(DoctorDayOffResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddDayOff(
        Guid doctorId,
        [FromBody] CreateDoctorDayOffRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        if (!await CanAccessDoctorScheduleAsync(doctorId))
        {
            return Forbid();
        }

        var result = await _scheduleService.AddDayOffAsync(
            userId.Value,
            doctorId,
            request,
            cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpDelete("{doctorId:guid}/days-off/{dayOffId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanAccessDoctorSchedule)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDayOff(
        Guid doctorId,
        Guid dayOffId,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        if (!await CanAccessDoctorScheduleAsync(doctorId))
        {
            return Forbid();
        }

        var result = await _scheduleService.DeleteDayOffAsync(
            userId.Value,
            doctorId,
            dayOffId,
            cancellationToken);

        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return Ok(new { message = "Day off deleted successfully." });
    }

    [HttpGet("{doctorId:guid}/agenda/daily")]
    [Authorize(Policy = AuthorizationPolicies.CanAccessDoctorSchedule)]
    [ProducesResponseType(typeof(DoctorDailyAgendaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDailyAgenda(
        Guid doctorId,
        [FromQuery] DateOnly? date = null,
        CancellationToken cancellationToken = default)
    {
        if (!await CanAccessDoctorScheduleAsync(doctorId))
        {
            return Forbid();
        }

        var result = await _scheduleService.GetDailyAgendaAsync(doctorId, date, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("{doctorId:guid}/agenda/weekly")]
    [Authorize(Policy = AuthorizationPolicies.CanAccessDoctorSchedule)]
    [ProducesResponseType(typeof(DoctorWeeklyAgendaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetWeeklyAgenda(
        Guid doctorId,
        [FromQuery] DateOnly? weekStartDate = null,
        CancellationToken cancellationToken = default)
    {
        if (!await CanAccessDoctorScheduleAsync(doctorId))
        {
            return Forbid();
        }

        var result = await _scheduleService.GetWeeklyAgendaAsync(doctorId, weekStartDate, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("me/agenda/daily")]
    [Authorize(Policy = AuthorizationPolicies.DoctorOnly)]
    [ProducesResponseType(typeof(DoctorDailyAgendaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOwnDailyAgenda(
        [FromQuery] DateOnly? date = null,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var doctorIdResult = await _scheduleService.GetDoctorIdByUserIdAsync(userId.Value, cancellationToken);
        if (!doctorIdResult.Succeeded)
        {
            return this.ToActionResult(doctorIdResult);
        }

        var result = await _scheduleService.GetDailyAgendaAsync(doctorIdResult.Data, date, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("me/agenda/weekly")]
    [Authorize(Policy = AuthorizationPolicies.DoctorOnly)]
    [ProducesResponseType(typeof(DoctorWeeklyAgendaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOwnWeeklyAgenda(
        [FromQuery] DateOnly? weekStartDate = null,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var doctorIdResult = await _scheduleService.GetDoctorIdByUserIdAsync(userId.Value, cancellationToken);
        if (!doctorIdResult.Succeeded)
        {
            return this.ToActionResult(doctorIdResult);
        }

        var result = await _scheduleService.GetWeeklyAgendaAsync(doctorIdResult.Data, weekStartDate, cancellationToken);
        return this.ToActionResult(result);
    }

    private async Task<bool> CanAccessDoctorScheduleAsync(Guid doctorId)
    {
        var result = await _authorizationService.AuthorizeAsync(
            User,
            doctorId,
            new DoctorScheduleAccessRequirement());

        return result.Succeeded;
    }
}
