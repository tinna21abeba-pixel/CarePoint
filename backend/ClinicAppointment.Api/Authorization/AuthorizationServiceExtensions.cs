using ClinicAppointment.Api.Authorization.Handlers;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.AspNetCore.Authorization;

namespace ClinicAppointment.Api.Authorization;

/// <summary>
/// Registers all role-based policies, resource authorization handlers, and custom 401/403 response formatting.
/// </summary>
public static class AuthorizationServiceExtensions
{
    public static IServiceCollection AddClinicAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.PatientOnly, policy =>
                policy.RequireRole(nameof(UserRole.Patient)));

            options.AddPolicy(AuthorizationPolicies.DoctorOnly, policy =>
                policy.RequireRole(nameof(UserRole.Doctor)));

            options.AddPolicy(AuthorizationPolicies.ReceptionistOnly, policy =>
                policy.RequireRole(nameof(UserRole.Receptionist)));

            options.AddPolicy(AuthorizationPolicies.AdminOnly, policy =>
                policy.RequireRole(nameof(UserRole.Admin)));
            
            options.AddPolicy(AuthorizationPolicies.CanRegisterWalkInPatients, policy =>
                policy.RequireRole(nameof(UserRole.Receptionist)));

            options.AddPolicy(AuthorizationPolicies.CanCheckInPatients, policy =>
                policy.RequireRole(nameof(UserRole.Receptionist)));

           
            options.AddPolicy(AuthorizationPolicies.CanManageAppointments, policy =>
                policy.RequireRole(
                    nameof(UserRole.Patient),
                    nameof(UserRole.Receptionist),
                    nameof(UserRole.Admin)));

            
            options.AddPolicy(AuthorizationPolicies.CanAccessDoctorSchedule, policy =>
                policy.RequireRole(nameof(UserRole.Doctor), nameof(UserRole.Admin)));

            
            options.AddPolicy(AuthorizationPolicies.CanViewDoctorPatients, policy =>
                policy.RequireRole(nameof(UserRole.Doctor)));

            options.AddPolicy(AuthorizationPolicies.CanReadVisitNotes, policy =>
                policy.RequireRole(nameof(UserRole.Patient), nameof(UserRole.Doctor)));

            options.AddPolicy(AuthorizationPolicies.CanWriteVisitNotes, policy =>
                policy.RequireRole(nameof(UserRole.Doctor)));

          
            options.AddPolicy(AuthorizationPolicies.CanManageDoctors, policy =>
                policy.RequireRole(nameof(UserRole.Admin)));

            options.AddPolicy(AuthorizationPolicies.CanManageSpecialties, policy =>
                policy.RequireRole(nameof(UserRole.Admin)));

            options.AddPolicy(AuthorizationPolicies.CanManageStaffAccounts, policy =>
                policy.RequireRole(nameof(UserRole.Admin)));

            options.AddPolicy(AuthorizationPolicies.CanViewReportsAndAuditLogs, policy =>
                policy.RequireRole(nameof(UserRole.Admin)));
        });

        
        services.AddScoped<IAuthorizationHandler, PatientAccessHandler>();
        services.AddScoped<IAuthorizationHandler, DoctorScheduleAccessHandler>();
        services.AddScoped<IAuthorizationHandler, DoctorPatientAccessHandler>();
        services.AddScoped<IAuthorizationHandler, AppointmentAccessHandler>();
        services.AddScoped<IAuthorizationHandler, VisitNoteAccessHandler>();

        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ClinicAuthorizationMiddlewareResultHandler>();

        return services;
    }
}
