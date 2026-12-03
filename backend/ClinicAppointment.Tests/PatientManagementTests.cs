using System.Security.Claims;
using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Controllers;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Patients;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicAppointment.Tests;

public class PatientManagementTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _db;

    private readonly User _patientUserA;
    private readonly Patient _patientA;
    private readonly User _patientUserB;
    private readonly Patient _patientB;
    private readonly User _doctorUser1;
    private readonly Doctor _doctor1;
    private readonly User _doctorUser2;
    private readonly Doctor _doctor2;
    private readonly User _receptionistUser;
    private readonly User _adminUser;

    public PatientManagementTests()
    {
        var dbName = $"PatientMgmtTests_{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(dbName));
        services.AddClinicAuthorization();
        services.AddScoped<IPatientService, PatientService>();

        _serviceProvider = services.BuildServiceProvider();
        _db = _serviceProvider.GetRequiredService<ApplicationDbContext>();

        var specialty = new Specialty { Id = Guid.NewGuid(), Name = "General Medicine" };

        _patientUserA = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Alice Patient",
            Email = "alice@test.com",
            PhoneNumber = "+15550001",
            PasswordHash = "hash",
            Role = UserRole.Patient,
            IsActive = true
        };
        _patientA = new Patient
        {
            Id = Guid.NewGuid(),
            UserId = _patientUserA.Id,
            FullName = _patientUserA.FullName,
            PhoneNumber = _patientUserA.PhoneNumber,
            DateOfBirth = new DateOnly(1992, 3, 10),
            Gender = Gender.Female
        };

        _patientUserB = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Bob Patient",
            Email = "bob@test.com",
            PhoneNumber = "+15550002",
            PasswordHash = "hash",
            Role = UserRole.Patient,
            IsActive = true
        };
        _patientB = new Patient
        {
            Id = Guid.NewGuid(),
            UserId = _patientUserB.Id,
            FullName = _patientUserB.FullName,
            PhoneNumber = _patientUserB.PhoneNumber,
            DateOfBirth = new DateOnly(1988, 7, 20),
            Gender = Gender.Male
        };

        _doctorUser1 = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Dr. One",
            Email = "doc1@test.com",
            PasswordHash = "hash",
            Role = UserRole.Doctor,
            IsActive = true
        };
        _doctor1 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser1.Id, SpecialtyId = specialty.Id };

        _doctorUser2 = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Dr. Two",
            Email = "doc2@test.com",
            PasswordHash = "hash",
            Role = UserRole.Doctor,
            IsActive = true
        };
        _doctor2 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser2.Id, SpecialtyId = specialty.Id };

        _receptionistUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Front Desk",
            Email = "reception@test.com",
            PasswordHash = "hash",
            Role = UserRole.Receptionist,
            IsActive = true
        };

        _adminUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Clinic Admin",
            Email = "admin@test.com",
            PasswordHash = "hash",
            Role = UserRole.Admin,
            IsActive = true
        };

        var appt1 = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = _patientA.Id,
            DoctorId = _doctor1.Id,
            StartTime = DateTime.UtcNow.AddDays(-5),
            EndTime = DateTime.UtcNow.AddDays(-5).AddMinutes(30),
            Status = AppointmentStatus.Completed,
            VisitReason = "Annual checkup"
        };

        var appt2 = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = _patientA.Id,
            DoctorId = _doctor2.Id,
            StartTime = DateTime.UtcNow.AddDays(-2),
            EndTime = DateTime.UtcNow.AddDays(-2).AddMinutes(30),
            Status = AppointmentStatus.Completed,
            VisitReason = "Follow-up"
        };

        var note1 = new VisitNote
        {
            Id = Guid.NewGuid(),
            AppointmentId = appt1.Id,
            DoctorId = _doctor1.Id,
            PatientId = _patientA.Id,
            Note = "Doctor 1 private clinical summary"
        };

        var note2 = new VisitNote
        {
            Id = Guid.NewGuid(),
            AppointmentId = appt2.Id,
            DoctorId = _doctor2.Id,
            PatientId = _patientA.Id,
            Note = "Doctor 2 private clinical summary"
        };

        _db.Specialties.Add(specialty);
        _db.Users.AddRange(_patientUserA, _patientUserB, _doctorUser1, _doctorUser2, _receptionistUser, _adminUser);
        _db.Patients.AddRange(_patientA, _patientB);
        _db.Doctors.AddRange(_doctor1, _doctor2);
        _db.Appointments.AddRange(appt1, appt2);
        _db.VisitNotes.AddRange(note1, note2);
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _serviceProvider.Dispose();
    }

    [Fact]
    public async Task Patient_CanViewAndUpdateOwnProfile_AndSyncsUserRecord()
    {
        var controller = CreateController(_patientUserA);

        var getResult = await controller.GetOwnProfile(CancellationToken.None) as ObjectResult;
        Assert.NotNull(getResult);
        Assert.Equal(StatusCodes.Status200OK, getResult.StatusCode);
        var profile = Assert.IsType<PatientProfileResponseDto>(getResult.Value);
        Assert.Equal("Alice Patient", profile.FullName);
        Assert.False(profile.IsWalkIn);

        var updateResult = await controller.UpdateOwnProfile(new UpdatePatientProfileRequestDto
        {
            FullName = "Alice Updated",
            PhoneNumber = "+15559999",
            DateOfBirth = new DateOnly(1992, 3, 11),
            Gender = Gender.Female
        }, CancellationToken.None) as ObjectResult;

        Assert.NotNull(updateResult);
        Assert.Equal(StatusCodes.Status200OK, updateResult.StatusCode);
        var updated = Assert.IsType<PatientProfileResponseDto>(updateResult.Value);
        Assert.Equal("Alice Updated", updated.FullName);

        var dbUser = await _db.Users.AsNoTracking().FirstAsync(u => u.Id == _patientUserA.Id);
        Assert.Equal("Alice Updated", dbUser.FullName);
        Assert.Equal("+15559999", dbUser.PhoneNumber);
    }

    [Fact]
    public async Task UpdateOwnProfile_RejectsFutureDateOfBirth()
    {
        var controller = CreateController(_patientUserA);

        var result = await controller.UpdateOwnProfile(new UpdatePatientProfileRequestDto
        {
            FullName = "Alice",
            PhoneNumber = "+15550001",
            DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
            Gender = Gender.Female
        }, CancellationToken.None) as ObjectResult;

        Assert.NotNull(result);
        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
    }

    [Fact]
    public async Task Receptionist_CanRegisterWalkInPatient_WithoutLoginAccount()
    {
        var controller = CreateController(_receptionistUser);

        var createdResult = await controller.RegisterWalkIn(new RegisterWalkInPatientRequestDto
        {
            FullName = "Walk-In Visitor",
            PhoneNumber = "+15557778888",
            DateOfBirth = new DateOnly(1980, 1, 15),
            Gender = Gender.Male
        }, CancellationToken.None) as CreatedAtActionResult;

        Assert.NotNull(createdResult);
        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);
        var dto = Assert.IsType<PatientProfileResponseDto>(createdResult.Value);
        Assert.True(dto.IsWalkIn);
        Assert.Null(dto.UserId);
        Assert.Equal("Walk-In Visitor", dto.FullName);
    }

    [Fact]
    public async Task DependentLifecycle_WorksAndPreservesPatientRecordOnRemoval()
    {
        var controller = CreateController(_patientUserA);

        // Add dependent
        var addResult = await controller.AddDependent(new CreateDependentRequestDto
        {
            FullName = "Child Patient",
            DateOfBirth = new DateOnly(2018, 6, 1),
            Gender = Gender.Female,
            Relationship = "Child"
        }, CancellationToken.None) as CreatedAtActionResult;

        Assert.NotNull(addResult);
        Assert.Equal(StatusCodes.Status201Created, addResult.StatusCode);
        var dependent = Assert.IsType<DependentResponseDto>(addResult.Value);
        Assert.Equal("+15550001", dependent.PhoneNumber); // Inherited from guardian

        // Patient A can view dependent's profile via resource authorization
        var viewDependent = await controller.GetPatientById(dependent.DependentPatientId, CancellationToken.None) as ObjectResult;
        Assert.NotNull(viewDependent);
        Assert.Equal(StatusCodes.Status200OK, viewDependent.StatusCode);

        // Patient B cannot view Patient A's dependent
        var patientBController = CreateController(_patientUserB);
        var forbidden = await patientBController.GetPatientById(dependent.DependentPatientId, CancellationToken.None);
        Assert.IsType<ForbidResult>(forbidden);

        // Update dependent
        var updateResult = await controller.UpdateDependent(dependent.DependentId, new UpdateDependentRequestDto
        {
            FullName = "Child Updated",
            PhoneNumber = "+15551234",
            DateOfBirth = new DateOnly(2018, 6, 1),
            Gender = Gender.Female,
            Relationship = "Daughter"
        }, CancellationToken.None) as ObjectResult;

        Assert.NotNull(updateResult);
        Assert.Equal(StatusCodes.Status200OK, updateResult.StatusCode);
        var updatedDependent = Assert.IsType<DependentResponseDto>(updateResult.Value);
        Assert.Equal("Child Updated", updatedDependent.FullName);
        Assert.Equal("Daughter", updatedDependent.Relationship);

        // Block removal if dependent has an active Confirmed appointment
        _db.Appointments.Add(new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = dependent.DependentPatientId,
            DoctorId = _doctor1.Id,
            StartTime = DateTime.UtcNow.AddDays(3),
            EndTime = DateTime.UtcNow.AddDays(3).AddMinutes(30),
            Status = AppointmentStatus.Confirmed
        });
        await _db.SaveChangesAsync();

        var conflictResult = await controller.RemoveDependent(dependent.DependentId, CancellationToken.None) as ObjectResult;
        Assert.NotNull(conflictResult);
        Assert.Equal(StatusCodes.Status409Conflict, conflictResult.StatusCode);

        // Cancel appointment, then remove dependent link cleanly
        var appt = await _db.Appointments.FirstAsync(a => a.PatientId == dependent.DependentPatientId);
        appt.Status = AppointmentStatus.Cancelled;
        await _db.SaveChangesAsync();

        var deleteResult = await controller.RemoveDependent(dependent.DependentId, CancellationToken.None) as OkObjectResult;
        Assert.NotNull(deleteResult);
        Assert.Equal(StatusCodes.Status200OK, deleteResult.StatusCode);

        // Underlying Patient row is preserved (BR-10)
        Assert.True(await _db.Patients.AnyAsync(p => p.Id == dependent.DependentPatientId));
    }

    [Fact]
    public async Task VisitHistory_ProtectsPrivateVisitNotes_ByRole()
    {
        // Patient sees their own visit notes
        var patientController = CreateController(_patientUserA);
        var patientHistory = (await patientController.GetOwnVisitHistory(CancellationToken.None) as ObjectResult)?.Value as IReadOnlyList<PatientVisitHistoryItemDto>;
        Assert.NotNull(patientHistory);
        Assert.Equal(2, patientHistory.Count);
        Assert.All(patientHistory, h => Assert.False(string.IsNullOrEmpty(h.VisitSummary)));

        // Doctor 1 sees Patient A's history (has appointment), with ONLY Doctor 1's note visible
        var doctorController = CreateController(_doctorUser1);
        var docHistory = (await doctorController.GetPatientVisitHistory(_patientA.Id, CancellationToken.None) as ObjectResult)?.Value as IReadOnlyList<PatientVisitHistoryItemDto>;
        Assert.NotNull(docHistory);
        Assert.Equal("Doctor 1 private clinical summary", docHistory.Single(h => h.DoctorId == _doctor1.Id).VisitSummary);
        Assert.Null(docHistory.Single(h => h.DoctorId == _doctor2.Id).VisitSummary);

        // Doctor 1 is FORBIDDEN from viewing Patient B (no appointments with Doctor 1)
        var docForbidden = await doctorController.GetPatientVisitHistory(_patientB.Id, CancellationToken.None);
        Assert.IsType<ForbidResult>(docForbidden);

        // Receptionist & Admin see appointment history, NEVER VisitSummary
        var receptionistController = CreateController(_receptionistUser);
        var recHistory = (await receptionistController.GetPatientVisitHistory(_patientA.Id, CancellationToken.None) as ObjectResult)?.Value as IReadOnlyList<PatientVisitHistoryItemDto>;
        Assert.NotNull(recHistory);
        Assert.All(recHistory, h => Assert.Null(h.VisitSummary));

        var adminController = CreateController(_adminUser);
        var adminHistory = (await adminController.GetPatientVisitHistory(_patientA.Id, CancellationToken.None) as ObjectResult)?.Value as IReadOnlyList<PatientVisitHistoryItemDto>;
        Assert.NotNull(adminHistory);
        Assert.All(adminHistory, h => Assert.Null(h.VisitSummary));
    }

    private PatientsController CreateController(User user)
    {
        var scope = _serviceProvider.CreateScope();
        var patientService = scope.ServiceProvider.GetRequiredService<IPatientService>();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        return new PatientsController(patientService, authService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
                }
            }
        };
    }
}
