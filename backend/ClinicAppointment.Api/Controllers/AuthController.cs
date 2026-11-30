using System.Security.Claims;
using ClinicAppointment.Api.DTOs.Auth;
using ClinicAppointment.Api.Options;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ClinicAppointment.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly JwtSettings _jwtSettings;

    public AuthController(IAuthService authService, IOptions<JwtSettings> jwtOptions)
    {
        _authService = authService;
        _jwtSettings = jwtOptions.Value;
    }

    /// <summary>
    /// Registers a new patient account and signs them in via an httpOnly JWT cookie.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterPatientRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterPatientAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        AppendAuthCookie(result.Token!, result.ExpiresAtUtc!.Value);
        return CreatedAtAction(nameof(GetCurrentUser), result.Response);
    }

    /// <summary>
    /// Authenticates any user role (Patient, Doctor, Receptionist, Admin) and issues an httpOnly JWT cookie.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        AppendAuthCookie(result.Token!, result.ExpiresAtUtc!.Value);
        return Ok(result.Response);
    }

    /// <summary>
    /// Logs out the current user by clearing the httpOnly authentication cookie.
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(userIdClaim, out var userId))
        {
            await _authService.RecordLogoutAsync(userId, cancellationToken);
        }

        Response.Cookies.Delete(_jwtSettings.CookieName, BuildCookieOptions(expiresUtc: null));
        return Ok(new { message = "Logged out successfully." });
    }

    /// <summary>
    /// Returns the currently authenticated user's basic profile to verify JWT authentication.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(CurrentUserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        var currentUser = await _authService.GetCurrentUserAsync(userId, cancellationToken);
        if (currentUser is null)
        {
            return Unauthorized(new { message = "User account is no longer active." });
        }

        return Ok(currentUser);
    }

    private void AppendAuthCookie(string token, DateTime expiresAtUtc)
    {
        Response.Cookies.Append(
            _jwtSettings.CookieName,
            token,
            BuildCookieOptions(expiresAtUtc));
    }

    private CookieOptions BuildCookieOptions(DateTime? expiresUtc)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            IsEssential = true,
            Expires = expiresUtc.HasValue ? new DateTimeOffset(expiresUtc.Value, TimeSpan.Zero) : null
        };
    }
}
