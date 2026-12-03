using System.Security.Claims;
using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Controllers;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Appointments;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Options;
using ClinicAppointment.Api.Services;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicAppointment.Tests;

public class AppointmentBookingTests : IDisposable
{
    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _db;

    // Monday 2026-12-07 08:00:00 UTC
    private static readonly DateTimeOffset FixedNowUtc = new(2026, 12, 7, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly TodayDate = new(2026, 12, 7); // Monday
    private static readonly DateOnly NextMonday = new(2026, 12, 14); // Monday

    private readonly User _patientUserA;
    private readonly Patient _patientA;
    private readonly Patient _dependentOfA;
    private readonly User _patientUserB;
    private readonly Patient _patientB;
    private readonly Patient _walkInPatient;
    private readonly User _doctorUser1;
    private readonly Doctor _doctor1;
    private readonly User _doctorUser2;
    private readonly Doctor _doctor2;
    private readonly User _receptionistUser;
    private readonly User _adminUser;

    public AppointmentBookingTests()
    {
        var dbName = $"BookingTests_{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(dbName));
        services.AddClinicAuthorization();
        services.Configure<ClinicSettings>(opts =>
        {
            opts.MaxBookingDaysAhead = 60;
            opts.CancelRescheduleCutoffHours = 2;
            opts.TimeZoneId = "UTC";
        });
        services.Configure<NotificationSettings>(opts =>
        {
            opts.EnableEmail = true;
            opts.EnableSms = true;
            opts.SmsProvider = "Simulated";
            opts.ReminderLeadTimeHours = 24;
        });
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(FixedNowUtc));
        services.AddScoped<IEmailSender, EmailSender>();
        services.AddScoped<ISmsSender, SimulatedSmsSender>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAppointmentService, AppointmentService>();

        _serviceProvider = services.BuildServiceProvider();
        _db = _serviceProvider.GetRequiredService<ApplicationDbContext>();

        var specialty = new Specialty { Id = Guid.NewGuid(), Name = "Family Medicine" };

        _patientUserA = CreateUser("Patient A", "pa@clinic.test", UserRole.Patient);
        _patientA = new Patient { Id = Guid.NewGuid(), UserId = _patientUserA.Id, FullName = _patientUserA.FullName };
        _dependentOfA = new Patient { Id = Guid.NewGuid(), UserId = null, FullName = "Dependent A" };

        _patientUserB = CreateUser("Patient B", "pb@clinic.test", UserRole.Patient);
        _patientB = new Patient { Id = Guid.NewGuid(), UserId = _patientUserB.Id, FullName = _patientUserB.FullName };

        _walkInPatient = new Patient { Id = Guid.NewGuid(), UserId = null, FullName = "Walk-In", PhoneNumber = "+15559000" };

        _doctorUser1 = CreateUser("Dr. One", "d1@clinic.test", UserRole.Doctor);
        _doctor1 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser1.Id, SpecialtyId = specialty.Id };

        _doctorUser2 = CreateUser("Dr. Two", "d2@clinic.test", UserRole.Doctor);
        _doctor2 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser2.Id, SpecialtyId = specialty.Id };

        _receptionistUser = CreateUser("Receptionist", "rec@clinic.test", UserRole.Receptionist);
        _adminUser = CreateUser("Admin", "admin@clinic.test", UserRole.Admin);

        _db.Specialties.Add(specialty);
        _db.Users.AddRange(_patientUserA, _patientUserB, _doctorUser1, _doctorUser2, _receptionistUser, _adminUser);
        _db.Patients.AddRange(_patientA, _dependentOfA, _patientB, _walkInPatient);
        _db.Dependents.Add(new Dependent
        {
            Id = Guid.NewGuid(),
            GuardianPatientId = _patientA.Id,
            DependentPatientId = _dependentOfA.Id,
            Relationship = "Child"
        });
        _db.Doctors.AddRange(_doctor1, _doctor2);

       
        _db.DoctorSchedules.AddRange(
            new DoctorSchedule
            {
                Id = Guid.NewGuid(),
                DoctorId = _doctor1.Id,
                DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(8, 30),
                EndTime = new TimeOnly(13, 0),
                AppointmentDuration = 30,
                IsActive = true
            },
            new DoctorSchedule
            {
                Id = Guid.NewGuid(),
                DoctorId = _doctor2.Id,
                DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(8, 30),
                EndTime = new TimeOnly(13, 0),
                AppointmentDuration = 30,
                IsActive = true
            });
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _serviceProvider.Dispose();
    }

    [Fact]
    public async Task Booking_EnforcesRoleRulesAndPreventsDoctorAndPatientOverlaps()
    {
        var patientAController = CreateController(_patientUserA);
        var patientBController = CreateController(_patientUserB);
        var slot1 = NextMonday.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc);
        var slot2 = NextMonday.ToDateTime(new TimeOnly(9, 30), DateTimeKind.Utc);

        
        var selfBook = await patientAController.BookAppointment(new CreateAppointmentRequestDto
        {
            DoctorId = _doctor1.Id,
            StartTimeUtc = slot1,
            VisitReason = "Fever"
        }, CancellationToken.None) as CreatedAtActionResult;
        Assert.NotNull(selfBook);
        Assert.Equal(StatusCodes.Status201Created, selfBook.StatusCode);

      
        var depBook = await patientAController.BookAppointment(new CreateAppointmentRequestDto
        {
            PatientId = _dependentOfA.Id,
            DoctorId = _doctor1.Id,
            StartTimeUtc = slot2,
            VisitReason = "Pediatric check"
        }, CancellationToken.None) as CreatedAtActionResult;
        Assert.NotNull(depBook);
        Assert.Equal(StatusCodes.Status201Created, depBook.StatusCode);

    
        var forbiddenOther = await patientAController.BookAppointment(new CreateAppointmentRequestDto
        {
            PatientId = _patientB.Id,
            DoctorId = _doctor1.Id,
            StartTimeUtc = NextMonday.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc)
        }, CancellationToken.None);
        Assert.IsType<ForbidResult>(forbiddenOther);

        
        var doctorDoubleBook = await patientBController.BookAppointment(new CreateAppointmentRequestDto
        {
            DoctorId = _doctor1.Id,
            StartTimeUtc = slot1
        }, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status409Conflict, doctorDoubleBook!.StatusCode);

        
        var patientOverlap = await patientAController.BookAppointment(new CreateAppointmentRequestDto
        {
            DoctorId = _doctor2.Id,
            StartTimeUtc = slot1
        }, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status409Conflict, patientOverlap!.StatusCode);

       
        Assert.Equal(2, await _db.Notifications.CountAsync(n => n.Type == NotificationType.BookingConfirmation));
    }

    [Fact]
    public async Task ReceptionistAdminAndDoctorFollowUpBooking_WorkWithProperRestrictions()
    {
        var recController = CreateController(_receptionistUser);
        var adminController = CreateController(_adminUser);
        var doc1Controller = CreateController(_doctorUser1);

       
        var recBook = await recController.BookAppointment(new CreateAppointmentRequestDto
        {
            PatientId = _walkInPatient.Id,
            DoctorId = _doctor1.Id,
            StartTimeUtc = NextMonday.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc),
            VisitReason = "Walk-in consultation"
        }, CancellationToken.None) as CreatedAtActionResult;
        Assert.Equal(StatusCodes.Status201Created, recBook!.StatusCode);

     
        var adminBook = await adminController.BookAppointment(new CreateAppointmentRequestDto
        {
            PatientId = _patientB.Id,
            DoctorId = _doctor2.Id,
            StartTimeUtc = NextMonday.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc)
        }, CancellationToken.None) as CreatedAtActionResult;
        Assert.Equal(StatusCodes.Status201Created, adminBook!.StatusCode);

      
        var followUpOk = await doc1Controller.BookAppointment(new CreateAppointmentRequestDto
        {
            PatientId = _walkInPatient.Id,
            DoctorId = _doctor1.Id,
            StartTimeUtc = NextMonday.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
            VisitReason = "Follow-up"
        }, CancellationToken.None) as CreatedAtActionResult;
        Assert.Equal(StatusCodes.Status201Created, followUpOk!.StatusCode);

        
        var followUpUnassignedPatient = await doc1Controller.BookAppointment(new CreateAppointmentRequestDto
        {
            PatientId = _patientB.Id,
            DoctorId = _doctor1.Id,
            StartTimeUtc = NextMonday.ToDateTime(new TimeOnly(10, 30), DateTimeKind.Utc)
        }, CancellationToken.None);
        Assert.IsType<ForbidResult>(followUpUnassignedPatient);

        
        var followUpWrongDoctor = await doc1Controller.BookAppointment(new CreateAppointmentRequestDto
        {
            PatientId = _walkInPatient.Id,
            DoctorId = _doctor2.Id,
            StartTimeUtc = NextMonday.ToDateTime(new TimeOnly(10, 30), DateTimeKind.Utc)
        }, CancellationToken.None);
        Assert.IsType<ForbidResult>(followUpWrongDoctor);
    }

    [Fact]
    public async Task TwoHourCutoff_BlocksPatient_AllowsReceptionistAndAdmin()
    {
        var patientController = CreateController(_patientUserA);
        var recController = CreateController(_receptionistUser);
        var adminController = CreateController(_adminUser);

       
        var withinCutoffSlot = TodayDate.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc);
        var afterCutoffNewSlot = TodayDate.ToDateTime(new TimeOnly(11, 0), DateTimeKind.Utc);

        var booked = Assert.IsType<AppointmentResponseDto>(
            ((await patientController.BookAppointment(new CreateAppointmentRequestDto
            {
                DoctorId = _doctor1.Id,
                StartTimeUtc = withinCutoffSlot
            }, CancellationToken.None)) as CreatedAtActionResult)!.Value);

        
        var patientCancel = await patientController.CancelAppointment(
            booked.AppointmentId,
            new CancelAppointmentRequestDto { CancellationReason = "Late" },
            CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, patientCancel!.StatusCode);

       
        var patientReschedule = await patientController.RescheduleAppointment(
            booked.AppointmentId,
            new RescheduleAppointmentRequestDto { NewStartTimeUtc = afterCutoffNewSlot },
            CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, patientReschedule!.StatusCode);

        
        var recReschedule = await recController.RescheduleAppointment(
            booked.AppointmentId,
            new RescheduleAppointmentRequestDto { NewStartTimeUtc = afterCutoffNewSlot },
            CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, recReschedule!.StatusCode);
        var rescheduled = Assert.IsType<AppointmentResponseDto>(recReschedule.Value);
        Assert.Equal(booked.AppointmentId, rescheduled.RescheduledFromId);
        Assert.Equal(AppointmentStatus.Confirmed, rescheduled.Status);

        var oldInDb = await _db.Appointments.AsNoTracking().FirstAsync(a => a.Id == booked.AppointmentId);
        Assert.Equal(AppointmentStatus.Cancelled, oldInDb.Status);

        
        var nearSlot = TodayDate.ToDateTime(new TimeOnly(9, 30), DateTimeKind.Utc);
        var nearAppt = Assert.IsType<AppointmentResponseDto>(
            ((await adminController.BookAppointment(new CreateAppointmentRequestDto
            {
                PatientId = _patientB.Id,
                DoctorId = _doctor1.Id,
                StartTimeUtc = nearSlot
            }, CancellationToken.None)) as CreatedAtActionResult)!.Value);

        var adminCancel = await adminController.CancelAppointment(
            nearAppt.AppointmentId,
            new CancelAppointmentRequestDto { CancellationReason = "Admin override" },
            CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, adminCancel!.StatusCode);
    }

    [Fact]
    public async Task DoctorCancel_RequiresReasonAndCreatesPatientNotification()
    {
        var patientController = CreateController(_patientUserA);
        var doc1Controller = CreateController(_doctorUser1);

        var booked = Assert.IsType<AppointmentResponseDto>(
            ((await patientController.BookAppointment(new CreateAppointmentRequestDto
            {
                DoctorId = _doctor1.Id,
                StartTimeUtc = NextMonday.ToDateTime(new TimeOnly(11, 0), DateTimeKind.Utc)
            }, CancellationToken.None)) as CreatedAtActionResult)!.Value);

      
        var missingReason = await doc1Controller.CancelAppointment(
            booked.AppointmentId,
            new CancelAppointmentRequestDto { CancellationReason = "   " },
            CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, missingReason!.StatusCode);

       
        var withReason = await doc1Controller.CancelAppointment(
            booked.AppointmentId,
            new CancelAppointmentRequestDto { CancellationReason = "Doctor emergency" },
            CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, withReason!.StatusCode);

        var cancelNotif = await _db.Notifications.FirstOrDefaultAsync(n =>
            n.AppointmentId == booked.AppointmentId &&
            n.Type == NotificationType.Cancellation);
        Assert.NotNull(cancelNotif);
        Assert.Contains("Doctor emergency", cancelNotif.Message);
    }

    [Fact]
    public async Task AppointmentLifecycle_EnforcesValidStatusTransitionsOnly()
    {
        var appt1 = Assert.IsType<AppointmentResponseDto>(
            ((await CreateController(_patientUserA).BookAppointment(new CreateAppointmentRequestDto
            {
                DoctorId = _doctor1.Id,
                StartTimeUtc = NextMonday.ToDateTime(new TimeOnly(11, 0), DateTimeKind.Utc)
            }, CancellationToken.None)) as CreatedAtActionResult)!.Value);

       
        var badComplete = await CreateController(_doctorUser1).Complete(appt1.AppointmentId, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, badComplete!.StatusCode);

       
        var checkedIn = await CreateController(_receptionistUser).CheckIn(appt1.AppointmentId, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, checkedIn!.StatusCode);
        Assert.Equal(AppointmentStatus.CheckedIn, Assert.IsType<AppointmentResponseDto>(checkedIn.Value).Status);

        
        var badNoShow = await CreateController(_doctorUser1).MarkNoShow(appt1.AppointmentId, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, badNoShow!.StatusCode);
        var badCancel = await CreateController(_receptionistUser).CancelAppointment(appt1.AppointmentId, new CancelAppointmentRequestDto(), CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, badCancel!.StatusCode);

       
        var completed = await CreateController(_doctorUser1).Complete(appt1.AppointmentId, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, completed!.StatusCode);
        Assert.Equal(AppointmentStatus.Completed, Assert.IsType<AppointmentResponseDto>(completed.Value).Status);

        
        var afterComplete = await CreateController(_receptionistUser).CheckIn(appt1.AppointmentId, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, afterComplete!.StatusCode);

       
        var appt2 = Assert.IsType<AppointmentResponseDto>(
            ((await CreateController(_patientUserA).BookAppointment(new CreateAppointmentRequestDto
            {
                DoctorId = _doctor1.Id,
                StartTimeUtc = NextMonday.ToDateTime(new TimeOnly(11, 30), DateTimeKind.Utc)
            }, CancellationToken.None)) as CreatedAtActionResult)!.Value);

        var noShow = await CreateController(_doctorUser1).MarkNoShow(appt2.AppointmentId, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, noShow!.StatusCode);
        Assert.Equal(AppointmentStatus.NoShow, Assert.IsType<AppointmentResponseDto>(noShow.Value).Status);
    }

    private AppointmentsController CreateController(User user)
    {
        var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAppointmentService>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        return new AppointmentsController(service, auth)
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
