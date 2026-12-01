using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.DTOs.Reports;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

/// <summary>
/// Admin-only endpoints for clinic operational reports and statistics.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AuthorizationPolicies.CanViewReportsAndAuditLogs)]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// Returns clinic summary metrics (appointments per day, busiest doctors,
    /// cancellation rate, no-show rate, and new patients), optionally filtered by date range and doctor.
    /// </summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(ClinicReportSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSummary(
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] Guid? doctorId = null,
        CancellationToken cancellationToken = default)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _reportService.GetSummaryReportAsync(
            adminUserId.Value,
            fromDate,
            toDate,
            doctorId,
            cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpGet("appointments-per-day")]
    [ProducesResponseType(typeof(IReadOnlyList<AppointmentsPerDayItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAppointmentsPerDay(
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] Guid? doctorId = null,
        CancellationToken cancellationToken = default)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _reportService.GetSummaryReportAsync(
            adminUserId.Value,
            fromDate,
            toDate,
            doctorId,
            cancellationToken);

        return result.Succeeded
            ? Ok(result.Data!.AppointmentsPerDay)
            : StatusCode(result.StatusCode, new { message = result.ErrorMessage });
    }

    [HttpGet("busiest-doctors")]
    [ProducesResponseType(typeof(IReadOnlyList<BusiestDoctorItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetBusiestDoctors(
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _reportService.GetSummaryReportAsync(
            adminUserId.Value,
            fromDate,
            toDate,
            doctorId: null,
            cancellationToken);

        return result.Succeeded
            ? Ok(result.Data!.BusiestDoctors)
            : StatusCode(result.StatusCode, new { message = result.ErrorMessage });
    }

    [HttpGet("new-patients")]
    [ProducesResponseType(typeof(IReadOnlyList<NewPatientsPerDayItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetNewPatients(
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _reportService.GetSummaryReportAsync(
            adminUserId.Value,
            fromDate,
            toDate,
            doctorId: null,
            cancellationToken);

        return result.Succeeded
            ? Ok(result.Data!.NewPatientsPerDay)
            : StatusCode(result.StatusCode, new { message = result.ErrorMessage });
    }
}
