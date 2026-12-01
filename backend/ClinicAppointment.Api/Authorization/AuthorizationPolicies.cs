namespace ClinicAppointment.Api.Authorization;

/// <summary>
/// Central policy name constants used across controllers and authorization configuration.
/// </summary>
public static class AuthorizationPolicies
{
    public const string PatientOnly = nameof(PatientOnly);
    public const string DoctorOnly = nameof(DoctorOnly);
    public const string ReceptionistOnly = nameof(ReceptionistOnly);
    public const string AdminOnly = nameof(AdminOnly);

    
    public const string CanRegisterWalkInPatients = nameof(CanRegisterWalkInPatients);
    public const string CanCheckInPatients = nameof(CanCheckInPatients);
    public const string CanManageAppointments = nameof(CanManageAppointments);
    public const string CanAccessDoctorSchedule = nameof(CanAccessDoctorSchedule);
    public const string CanViewDoctorPatients = nameof(CanViewDoctorPatients);

  
    public const string CanReadVisitNotes = nameof(CanReadVisitNotes);
    public const string CanWriteVisitNotes = nameof(CanWriteVisitNotes);

  
    public const string CanManageDoctors = nameof(CanManageDoctors);
    public const string CanManageSpecialties = nameof(CanManageSpecialties);
    public const string CanManageStaffAccounts = nameof(CanManageStaffAccounts);
    public const string CanViewReportsAndAuditLogs = nameof(CanViewReportsAndAuditLogs);
}
