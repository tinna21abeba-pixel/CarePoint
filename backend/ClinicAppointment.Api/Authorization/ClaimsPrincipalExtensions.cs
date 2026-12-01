using System.Security.Claims;
using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.Authorization;


public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal user)
    {
        var rawId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(rawId, out var userId) ? userId : null;
    }

    public static UserRole? GetUserRole(this ClaimsPrincipal user)
    {
        var rawRole = user.FindFirstValue(ClaimTypes.Role);
        return Enum.TryParse<UserRole>(rawRole, ignoreCase: false, out var role) ? role : null;
    }

    public static bool IsInUserRole(this ClaimsPrincipal user, UserRole role)
    {
        return user.GetUserRole() == role;
    }
}
