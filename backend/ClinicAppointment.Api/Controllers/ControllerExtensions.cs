using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ClinicAppointment.Api.Controllers;

internal static class ControllerExtensions
{
    public static IActionResult ToActionResult<T>(this ControllerBase controller, ServiceResult<T> result)
    {
        if (!result.Succeeded)
        {
            return controller.StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return controller.StatusCode(result.StatusCode, result.Data);
    }
}
