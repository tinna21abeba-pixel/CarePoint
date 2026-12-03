using System.Security.Claims;
using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Controllers;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.VisitNotes;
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

public class VisitNotesTests : IDisposable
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

    private readonly Appointment _completedApptAWithDoc1;
    private readonly Appointment _confirmedApptAWithDoc1;

    public VisitNotesTests()
    {
        var dbName = $"VisitNotesTests_{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(dbName));
        services.AddClinicAuthorization();
        services.AddScoped<IVisitNoteService, VisitNoteService>();

        _serviceProvider = services.BuildServiceProvider();
        _db = _serviceProvider.GetRequiredService<ApplicationDbContext>();

        var specialty = new Specialty { Id = Guid.NewGuid(), Name = "Neurology" };

        _patientUserA = CreateUser("Patient A", "pa@clinic.test", UserRole.Patient);
        _patientA = new Patient { Id = Guid.NewGuid(), UserId = _patientUserA.Id, FullName = _patientUserA.FullName };

        _patientUserB = CreateUser("Patient B", "pb@clinic.test", UserRole.Patient);
        _patientB = new Patient { Id = Guid.NewGuid(), UserId = _patientUserB.Id, FullName = _patientUserB.FullName };

        _doctorUser1 = CreateUser("Dr. One", "d1@clinic.test", UserRole.Doctor);
        _doctor1 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser1.Id, SpecialtyId = specialty.Id };

        _doctorUser2 = CreateUser("Dr. Two", "d2@clinic.test", UserRole.Doctor);
        _doctor2 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser2.Id, SpecialtyId = specialty.Id };

        _receptionistUser = CreateUser("Receptionist", "rec@clinic.test", UserRole.Receptionist);
        _adminUser = CreateUser("Admin", "admin@clinic.test", UserRole.Admin);

        _completedApptAWithDoc1 = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = _patientA.Id,
            DoctorId = _doctor1.Id,
            StartTime = DateTime.UtcNow.AddDays(-1),
            EndTime = DateTime.UtcNow.AddDays(-1).AddMinutes(30),
            Status = AppointmentStatus.Completed
        };

        _confirmedApptAWithDoc1 = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = _patientA.Id,
            DoctorId = _doctor1.Id,
            StartTime = DateTime.UtcNow.AddDays(1),
            EndTime = DateTime.UtcNow.AddDays(1).AddMinutes(30),
            Status = AppointmentStatus.Confirmed
        };

        _db.Specialties.Add(specialty);
        _db.Users.AddRange(_patientUserA, _patientUserB, _doctorUser1, _doctorUser2, _receptionistUser, _adminUser);
        _db.Patients.AddRange(_patientA, _patientB);
        _db.Doctors.AddRange(_doctor1, _doctor2);
        _db.Appointments.AddRange(_completedApptAWithDoc1, _confirmedApptAWithDoc1);
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _serviceProvider.Dispose();
    }

    [Fact]
    public async Task TreatingDoctor_CanCreateUpdateAndReadOwnVisitNotes_OnlyForCompletedAppointments()
    {
        // Cannot write a note for a non-completed appointment -> 400
        var nonCompletedResult = await CreateController(_doctorUser1).Create(new CreateVisitNoteRequestDto
        {
            AppointmentId = _confirmedApptAWithDoc1.Id,
            Note = "Too early"
        }, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, nonCompletedResult!.StatusCode);

        // Create visit note for completed appointment -> 201
        var createResult = await CreateController(_doctorUser1).Create(new CreateVisitNoteRequestDto
        {
            AppointmentId = _completedApptAWithDoc1.Id,
            Note = "Initial diagnosis and follow-up plan"
        }, CancellationToken.None) as CreatedAtActionResult;
        Assert.NotNull(createResult);
        Assert.Equal(StatusCodes.Status201Created, createResult.StatusCode);
        var created = Assert.IsType<VisitNoteResponseDto>(createResult.Value);
        Assert.Null(created.UpdatedAt);

        // Duplicate note for same appointment -> 409 Conflict
        var dupResult = await CreateController(_doctorUser1).Create(new CreateVisitNoteRequestDto
        {
            AppointmentId = _completedApptAWithDoc1.Id,
            Note = "Duplicate"
        }, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status409Conflict, dupResult!.StatusCode);

        // Update own note -> 200 OK with UpdatedAt set
        var updateResult = await CreateController(_doctorUser1).Update(created.VisitNoteId, new UpdateVisitNoteRequestDto
        {
            Note = "Updated clinical note"
        }, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, updateResult!.StatusCode);
        var updated = Assert.IsType<VisitNoteResponseDto>(updateResult.Value);
        Assert.Equal("Updated clinical note", updated.Note);
        Assert.NotNull(updated.UpdatedAt);

        // Audit logs record metadata without storing the confidential note text
        var logs = await _db.AuditLogs.AsNoTracking().ToListAsync();
        Assert.All(logs, log => Assert.DoesNotContain("Updated clinical note", log.Details ?? string.Empty));
    }

    [Fact]
    public async Task OnlyTreatingDoctorAndOwningPatient_CanReadVisitNote_ThroughApiAndService()
    {
        var created = Assert.IsType<VisitNoteResponseDto>(
            ((await CreateController(_doctorUser1).Create(new CreateVisitNoteRequestDto
            {
                AppointmentId = _completedApptAWithDoc1.Id,
                Note = "Confidential medical findings"
            }, CancellationToken.None)) as CreatedAtActionResult)!.Value);

        // Patient A can read by ID, by AppointmentId, and in /me list
        var byIdA = await CreateController(_patientUserA).GetById(created.VisitNoteId, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, byIdA!.StatusCode);

        var byApptA = await CreateController(_patientUserA).GetByAppointmentId(_completedApptAWithDoc1.Id, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, byApptA!.StatusCode);

        var myNotesA = Assert.IsAssignableFrom<IReadOnlyList<VisitNoteResponseDto>>(
            ((await CreateController(_patientUserA).GetMyVisitNotes(CancellationToken.None)) as ObjectResult)!.Value);
        Assert.Single(myNotesA);

        // Doctor 1 can read in /me list
        var doc1Notes = Assert.IsAssignableFrom<IReadOnlyList<VisitNoteResponseDto>>(
            ((await CreateController(_doctorUser1).GetMyVisitNotes(CancellationToken.None)) as ObjectResult)!.Value);
        Assert.Single(doc1Notes);

        // Other Patient (Patient B) and Other Doctor (Doctor 2) are FORBIDDEN at controller & service layers
        Assert.IsType<ForbidResult>(await CreateController(_patientUserB).GetById(created.VisitNoteId, CancellationToken.None));
        Assert.IsType<ForbidResult>(await CreateController(_doctorUser2).GetById(created.VisitNoteId, CancellationToken.None));
        Assert.IsType<ForbidResult>(await CreateController(_doctorUser2).Update(created.VisitNoteId, new UpdateVisitNoteRequestDto { Note = "Tamper" }, CancellationToken.None));

        var directService = _serviceProvider.CreateScope().ServiceProvider.GetRequiredService<IVisitNoteService>();
        Assert.Equal(StatusCodes.Status403Forbidden, (await directService.GetVisitNoteByIdAsync(_patientUserB.Id, UserRole.Patient, created.VisitNoteId)).StatusCode);
        Assert.Equal(StatusCodes.Status403Forbidden, (await directService.GetVisitNoteByIdAsync(_doctorUser2.Id, UserRole.Doctor, created.VisitNoteId)).StatusCode);
        Assert.Equal(StatusCodes.Status403Forbidden, (await directService.UpdateVisitNoteAsync(_doctorUser2.Id, UserRole.Doctor, created.VisitNoteId, new UpdateVisitNoteRequestDto { Note = "Tamper" })).StatusCode);
    }

    [Fact]
    public async Task ReceptionistAndAdmin_AreDeniedReadAndWrite_AtPolicyHandlerAndServiceLayers()
    {
        var created = Assert.IsType<VisitNoteResponseDto>(
            ((await CreateController(_doctorUser1).Create(new CreateVisitNoteRequestDto
            {
                AppointmentId = _completedApptAWithDoc1.Id,
                Note = "Confidential medical findings"
            }, CancellationToken.None)) as CreatedAtActionResult)!.Value);

        var scope = _serviceProvider.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var directService = scope.ServiceProvider.GetRequiredService<IVisitNoteService>();

        foreach (var restrictedUser in new[] { _receptionistUser, _adminUser })
        {
            var principal = CreatePrincipal(restrictedUser);

            // 1. Policy layer rejects both read and write
            Assert.False((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanReadVisitNotes)).Succeeded);
            Assert.False((await auth.AuthorizeAsync(principal, AuthorizationPolicies.CanWriteVisitNotes)).Succeeded);

            // 2. Controller resource authorization rejects
            Assert.IsType<ForbidResult>(await CreateController(restrictedUser).GetById(created.VisitNoteId, CancellationToken.None));
            Assert.IsType<ForbidResult>(await CreateController(restrictedUser).GetByAppointmentId(_completedApptAWithDoc1.Id, CancellationToken.None));
            Assert.IsType<ForbidResult>(await CreateController(restrictedUser).Create(new CreateVisitNoteRequestDto
            {
                AppointmentId = _completedApptAWithDoc1.Id,
                Note = "Unauthorized"
            }, CancellationToken.None));

            // 3. Service layer independently enforces 403 Forbidden
            Assert.Equal(StatusCodes.Status403Forbidden, (await directService.GetMyVisitNotesAsync(restrictedUser.Id, restrictedUser.Role)).StatusCode);
            Assert.Equal(StatusCodes.Status403Forbidden, (await directService.GetVisitNoteByIdAsync(restrictedUser.Id, restrictedUser.Role, created.VisitNoteId)).StatusCode);
            Assert.Equal(StatusCodes.Status403Forbidden, (await directService.GetVisitNoteByAppointmentIdAsync(restrictedUser.Id, restrictedUser.Role, _completedApptAWithDoc1.Id)).StatusCode);
            Assert.Equal(StatusCodes.Status403Forbidden, (await directService.CreateVisitNoteAsync(restrictedUser.Id, restrictedUser.Role, new CreateVisitNoteRequestDto { AppointmentId = _completedApptAWithDoc1.Id, Note = "X" })).StatusCode);
            Assert.Equal(StatusCodes.Status403Forbidden, (await directService.UpdateVisitNoteAsync(restrictedUser.Id, restrictedUser.Role, created.VisitNoteId, new UpdateVisitNoteRequestDto { Note = "X" })).StatusCode);
        }
    }

    private VisitNotesController CreateController(User user)
    {
        var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IVisitNoteService>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();

        return new VisitNotesController(service, auth)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = CreatePrincipal(user)
                }
            }
        };
    }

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

    private static User CreateUser(string fullName, string email, UserRole role) =>
        new()
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Email = email,
            PasswordHash = "hash",
            Role = role,
            IsActive = true
        };
}
