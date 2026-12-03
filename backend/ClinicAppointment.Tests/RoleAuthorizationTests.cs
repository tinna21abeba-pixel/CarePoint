using System.Security.Claims;
using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Authorization.Handlers;
using ClinicAppointment.Api.Authorization.Requirements;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicAppointment.Tests;

public class RoleAuthorizationTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _db;

    private readonly User _patientUserA;
    private readonly Patient _patientA;
    private readonly Patient _dependentOfA;
    private readonly User _patientUserB;
    private readonly Patient _patientB;
    private readonly User _inactivePatientUser;
    private readonly Patient _inactivePatient;

    private readonly User _doctorUser1;
    private readonly Doctor _doctor1;
    private readonly User _doctorUser2;
    private readonly Doctor _doctor2;

    private readonly User _receptionistUser;
    private readonly User _adminUser;

    private readonly Appointment _appointmentAWithDoctor1;
    private readonly Appointment _appointmentBWithDoctor2;
    private readonly VisitNote _visitNoteAWithDoctor1;
    private readonly VisitNote _visitNoteBWithDoctor2;

    public RoleAuthorizationTests()
    {
        var dbName = $"AuthTests_{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(dbName));
        services.AddClinicAuthorization();

        _serviceProvider = services.BuildServiceProvider();
        _db = _serviceProvider.GetRequiredService<ApplicationDbContext>();

        var specialty = new Specialty { Id = Guid.NewGuid(), Name = "Cardiology" };

        _patientUserA = CreateUser("Patient A", "patienta@test.com", UserRole.Patient);
        _patientA = new Patient { Id = Guid.NewGuid(), UserId = _patientUserA.Id, FullName = _patientUserA.FullName };

        // Dependent has no User login account (UserId is null)
        _dependentOfA = new Patient { Id = Guid.NewGuid(), UserId = null, FullName = "Child of A" };
        var dependentLink = new Dependent
        {
            Id = Guid.NewGuid(),
            GuardianPatientId = _patientA.Id,
            DependentPatientId = _dependentOfA.Id,
            Relationship = "Child"
        };

        _patientUserB = CreateUser("Patient B", "patientb@test.com", UserRole.Patient);
        _patientB = new Patient { Id = Guid.NewGuid(), UserId = _patientUserB.Id, FullName = _patientUserB.FullName };

        _inactivePatientUser = CreateUser("Inactive Patient", "inactive@test.com", UserRole.Patient, isActive: false);
        _inactivePatient = new Patient { Id = Guid.NewGuid(), UserId = _inactivePatientUser.Id, FullName = _inactivePatientUser.FullName };

        _doctorUser1 = CreateUser("Doctor 1", "doc1@test.com", UserRole.Doctor);
        _doctor1 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser1.Id, SpecialtyId = specialty.Id };

        _doctorUser2 = CreateUser("Doctor 2", "doc2@test.com", UserRole.Doctor);
        _doctor2 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser2.Id, SpecialtyId = specialty.Id };

        _receptionistUser = CreateUser("Receptionist", "reception@test.com", UserRole.Receptionist);
        _adminUser = CreateUser("Admin", "admin@test.com", UserRole.Admin);

        _appointmentAWithDoctor1 = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = _patientA.Id,
            DoctorId = _doctor1.Id,
            StartTime = DateTime.UtcNow.AddDays(1),
            EndTime = DateTime.UtcNow.AddDays(1).AddMinutes(30),
            Status = AppointmentStatus.Completed
        };

        _appointmentBWithDoctor2 = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = _patientB.Id,
            DoctorId = _doctor2.Id,
            StartTime = DateTime.UtcNow.AddDays(2),
            EndTime = DateTime.UtcNow.AddDays(2).AddMinutes(30),
            Status = AppointmentStatus.Confirmed
        };

        _visitNoteAWithDoctor1 = new VisitNote
        {
            Id = Guid.NewGuid(),
            AppointmentId = _appointmentAWithDoctor1.Id,
            DoctorId = _doctor1.Id,
            PatientId = _patientA.Id,
            Note = "Private clinical note for Patient A"
        };

        _visitNoteBWithDoctor2 = new VisitNote
        {
            Id = Guid.NewGuid(),
            AppointmentId = _appointmentBWithDoctor2.Id,
            DoctorId = _doctor2.Id,
            PatientId = _patientB.Id,
            Note = "Private clinical note for Patient B"
        };

        _db.Specialties.Add(specialty);
        _db.Users.AddRange(
            _patientUserA, _patientUserB, _inactivePatientUser,
            _doctorUser1, _doctorUser2, _receptionistUser, _adminUser);
        _db.Patients.AddRange(_patientA, _dependentOfA, _patientB, _inactivePatient);
        _db.Dependents.Add(dependentLink);
        _db.Doctors.AddRange(_doctor1, _doctor2);
        _db.Appointments.AddRange(_appointmentAWithDoctor1, _appointmentBWithDoctor2);
        _db.VisitNotes.AddRange(_visitNoteAWithDoctor1, _visitNoteBWithDoctor2);
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _serviceProvider.Dispose();
    }

    [Fact]
    public async Task Patient_CanAccessOwnProfile_ButNotOtherPatientsProfile()
    {
        var auth = GetAuthService();
        var principal = CreatePrincipal(_patientUserA);

        var ownResult = await auth.AuthorizeAsync(principal, _patientA.Id, new PatientAccessRequirement(allowDependent: false, allowStaff: false));
        var otherResult = await auth.AuthorizeAsync(principal, _patientB.Id, new PatientAccessRequirement(allowDependent: false, allowStaff: false));

        Assert.True(ownResult.Succeeded);
        Assert.False(otherResult.Succeeded);
    }

    [Fact]
    public async Task Patient_CanBookAndViewAppointments_ForSelfAndDependent_ButNotUnrelatedPatient()
    {
        var auth = GetAuthService();
        var principal = CreatePrincipal(_patientUserA);

        var policyResult = await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanManageAppointments);
        var selfResult = await auth.AuthorizeAsync(principal, _patientA.Id, new PatientAccessRequirement(allowDependent: true, allowStaff: true));
        var dependentResult = await auth.AuthorizeAsync(principal, _dependentOfA.Id, new PatientAccessRequirement(allowDependent: true, allowStaff: true));
        var unrelatedResult = await auth.AuthorizeAsync(principal, _patientB.Id, new PatientAccessRequirement(allowDependent: true, allowStaff: true));

        Assert.True(policyResult.Succeeded);
        Assert.True(selfResult.Succeeded);
        Assert.True(dependentResult.Succeeded);
        Assert.False(unrelatedResult.Succeeded);
    }

    [Fact]
    public async Task Patient_CanReadOwnVisitNotes_ButNotOthersOrWriteNotes()
    {
        var auth = GetAuthService();
        var principal = CreatePrincipal(_patientUserA);

        var readPolicy = await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanReadVisitNotes);
        var writePolicy = await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanWriteVisitNotes);
        var ownNote = await auth.AuthorizeAsync(principal, new VisitNoteResource(VisitNoteId: _visitNoteAWithDoctor1.Id), new VisitNoteAccessRequirement(VisitNoteAccessMode.Read));
        var otherNote = await auth.AuthorizeAsync(principal, new VisitNoteResource(VisitNoteId: _visitNoteBWithDoctor2.Id), new VisitNoteAccessRequirement(VisitNoteAccessMode.Read));
        var writeAttempt = await auth.AuthorizeAsync(principal, new VisitNoteResource(AppointmentId: _appointmentAWithDoctor1.Id), new VisitNoteAccessRequirement(VisitNoteAccessMode.Write));

        Assert.True(readPolicy.Succeeded);
        Assert.False(writePolicy.Succeeded);
        Assert.True(ownNote.Succeeded);
        Assert.False(otherNote.Succeeded);
        Assert.False(writeAttempt.Succeeded);
    }

    [Fact]
    public async Task InactivePatient_IsDeniedEvenWithValidClaims()
    {
        var auth = GetAuthService();
        var principal = CreatePrincipal(_inactivePatientUser);

        var result = await auth.AuthorizeAsync(principal, _inactivePatient.Id, new PatientAccessRequirement(allowDependent: false, allowStaff: false));

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Doctor_CanAccessAndManageOwnSchedule_ButNotAnotherDoctorsSchedule()
    {
        var auth = GetAuthService();
        var principal = CreatePrincipal(_doctorUser1);

        var policyResult = await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanAccessDoctorSchedule);
        var ownSchedule = await auth.AuthorizeAsync(principal, _doctor1.Id, new DoctorScheduleAccessRequirement());
        var otherSchedule = await auth.AuthorizeAsync(principal, _doctor2.Id, new DoctorScheduleAccessRequirement());

        Assert.True(policyResult.Succeeded);
        Assert.True(ownSchedule.Succeeded);
        Assert.False(otherSchedule.Succeeded);
    }

    [Fact]
    public async Task Doctor_CanViewOnlyPatientsWithAppointmentsWithThem()
    {
        var auth = GetAuthService();
        var principal = CreatePrincipal(_doctorUser1);

        var policyResult = await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanViewDoctorPatients);
        var assignedPatient = await auth.AuthorizeAsync(principal, _patientA.Id, new DoctorPatientAccessRequirement());
        var unassignedPatient = await auth.AuthorizeAsync(principal, _patientB.Id, new DoctorPatientAccessRequirement());

        Assert.True(policyResult.Succeeded);
        Assert.True(assignedPatient.Succeeded);
        Assert.False(unassignedPatient.Succeeded);
    }

    [Fact]
    public async Task Doctor_CanWriteAndReadOwnVisitNotes_ButNotOtherDoctorsNotes()
    {
        var auth = GetAuthService();
        var principal = CreatePrincipal(_doctorUser1);

        var ownRead = await auth.AuthorizeAsync(principal, new VisitNoteResource(VisitNoteId: _visitNoteAWithDoctor1.Id), new VisitNoteAccessRequirement(VisitNoteAccessMode.Read));
        var ownWrite = await auth.AuthorizeAsync(principal, new VisitNoteResource(AppointmentId: _appointmentAWithDoctor1.Id), new VisitNoteAccessRequirement(VisitNoteAccessMode.Write));
        var otherRead = await auth.AuthorizeAsync(principal, new VisitNoteResource(VisitNoteId: _visitNoteBWithDoctor2.Id), new VisitNoteAccessRequirement(VisitNoteAccessMode.Read));
        var otherWrite = await auth.AuthorizeAsync(principal, new VisitNoteResource(AppointmentId: _appointmentBWithDoctor2.Id), new VisitNoteAccessRequirement(VisitNoteAccessMode.Write));

        Assert.True(ownRead.Succeeded);
        Assert.True(ownWrite.Succeeded);
        Assert.False(otherRead.Succeeded);
        Assert.False(otherWrite.Succeeded);
    }

    [Fact]
    public async Task Receptionist_CanHandleWalkInsAppointmentsAndCheckIn_ButCannotReadVisitNotesOrManageAdminResources()
    {
        var auth = GetAuthService();
        var principal = CreatePrincipal(_receptionistUser);

        Assert.True((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanRegisterWalkInPatients)).Succeeded);
        Assert.True((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanCheckInPatients)).Succeeded);
        Assert.True((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanManageAppointments)).Succeeded);
        Assert.True((await auth.AuthorizeAsync(principal, _patientA.Id, new PatientAccessRequirement(allowDependent: true, allowStaff: true))).Succeeded);

        // Explicitly forbidden for Receptionist
        Assert.False((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanReadVisitNotes)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanWriteVisitNotes)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(principal, new VisitNoteResource(VisitNoteId: _visitNoteAWithDoctor1.Id), new VisitNoteAccessRequirement(VisitNoteAccessMode.Read))).Succeeded);
        Assert.False((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanManageSpecialties)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanManageStaffAccounts)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanManageDoctors)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanViewReportsAndAuditLogs)).Succeeded);
    }

    [Fact]
    public async Task Admin_CanManageDoctorsSpecialtiesStaffSchedulesAndReports_ButCannotReadVisitNotes()
    {
        var auth = GetAuthService();
        var principal = CreatePrincipal(_adminUser);

        Assert.True((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanManageDoctors)).Succeeded);
        Assert.True((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanManageSpecialties)).Succeeded);
        Assert.True((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanManageStaffAccounts)).Succeeded);
        Assert.True((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanViewReportsAndAuditLogs)).Succeeded);

        // Admin can manage ALL doctors' schedules
        Assert.True((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanAccessDoctorSchedule)).Succeeded);
        Assert.True((await auth.AuthorizeAsync(principal, _doctor1.Id, new DoctorScheduleAccessRequirement())).Succeeded);
        Assert.True((await auth.AuthorizeAsync(principal, _doctor2.Id, new DoctorScheduleAccessRequirement())).Succeeded);

        // Admin can NEVER read or write visit notes
        Assert.False((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanReadVisitNotes)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanWriteVisitNotes)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(principal, new VisitNoteResource(VisitNoteId: _visitNoteAWithDoctor1.Id), new VisitNoteAccessRequirement(VisitNoteAccessMode.Read))).Succeeded);
    }

    [Fact]
    public async Task AnonymousUser_IsDeniedAllProtectedPolicies()
    {
        var auth = GetAuthService();
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());

        Assert.False((await auth.AuthorizeAsync(anonymous, AuthorizationPolicies.PatientOnly)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(anonymous, AuthorizationPolicies.CanManageAppointments)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(anonymous, AuthorizationPolicies.CanAccessDoctorSchedule)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(anonymous, AuthorizationPolicies.CanRegisterWalkInPatients)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(anonymous, AuthorizationPolicies.CanManageDoctors)).Succeeded);
    }

    private IAuthorizationService GetAuthService()
    {
        var scope = _serviceProvider.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    }

    private static User CreateUser(string fullName, string email, UserRole role, bool isActive = true) =>
        new()
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Email = email,
            PasswordHash = "hashed",
            Role = role,
            IsActive = isActive
        };

    private static ClaimsPrincipal CreatePrincipal(User user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }
}
