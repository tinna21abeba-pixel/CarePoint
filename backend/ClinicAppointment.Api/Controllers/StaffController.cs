using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.DTOs.Staff;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

/// <summary>
/// Admin-only endpoints for creating and enabling/disabling clinic staff accounts.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AuthorizationPolicies.CanManageStaffAccounts)]
public class StaffController : ControllerBase
{
    private readonly IStaffService _staffService;

    public StaffController(IStaffService staffService)
    {
        _staffService = staffService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<StaffAccountResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetStaffAccounts(
        [FromQuery] UserRole? role = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _staffService.GetStaffAccountsAsync(role, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(StaffAccountResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateStaffAccount(
        [FromBody] CreateStaffRequestDto request,
        CancellationToken cancellationToken)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _staffService.CreateStaffAccountAsync(
            adminUserId.Value,
            request,
            cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpPatch("{userId:guid}/status")]
    [ProducesResponseType(typeof(StaffAccountResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserStatus(
        Guid userId,
        [FromBody] UpdateUserStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _staffService.SetUserActiveStatusAsync(
            adminUserId.Value,
            userId,
            request.IsActive,
            cancellationToken);

        return this.ToActionResult(result);
    }
}
