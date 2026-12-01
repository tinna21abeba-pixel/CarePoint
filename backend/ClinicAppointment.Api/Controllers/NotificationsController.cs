using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.DTOs.Notifications;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

/// <summary>
/// Exposes patient notification history and an Admin trigger for processing due 24-hour reminders.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly IAuthorizationService _authorizationService;

    public NotificationsController(
        INotificationService notificationService,
        IAuthorizationService authorizationService)
    {
        _notificationService = notificationService;
        _authorizationService = authorizationService;
    }

    [HttpGet("me")]
    [Authorize(Policy = AuthorizationPolicies.PatientOnly)]
    [ProducesResponseType(typeof(IReadOnlyList<NotificationResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMyNotifications(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var result = await _notificationService.GetMyNotificationsAsync(userId.Value, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("appointment/{appointmentId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<NotificationResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByAppointment(Guid appointmentId, CancellationToken cancellationToken)
    {
        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            appointmentId,
            new AppointmentAccessRequirement(AppointmentAccessMode.View));

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        var result = await _notificationService.GetAppointmentNotificationsAsync(appointmentId, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Manually triggers processing of all due scheduled notifications (e.g., 24-hour reminders) for Admin verification.
    /// </summary>
    [HttpPost("process-due")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType(typeof(NotificationDispatchSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ProcessDueNotifications(CancellationToken cancellationToken)
    {
        var summary = await _notificationService.ProcessDueNotificationsAsync(cancellationToken);
        return Ok(summary);
    }
}
