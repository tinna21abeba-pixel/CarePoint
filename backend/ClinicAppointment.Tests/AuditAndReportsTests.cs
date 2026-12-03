using System.Security.Claims;
using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Controllers;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.AuditLogs;
using ClinicAppointment.Api.DTOs.Auth;
using ClinicAppointment.Api.DTOs.Appointments;
using ClinicAppointment.Api.DTOs.Reports;
using ClinicAppointment.Api.DTOs.Schedules;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Options;
using ClinicAppointment.Api.Services;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicAppointment.Tests;

public class AuditAndReportsTests : IDisposable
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

    // Monday 2026-12-07 08:00:00 UTC
    private static readonly DateTimeOffset FixedNowUtc = new(2026, 12, 7, 8, 0, 0, TimeSpan.Zero);

    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _db;

    private readonly User _adminUser;
    private readonly User _receptionistUser;
    private readonly User _patientUser;
    private readonly Patient _patient;
    private readonly User _doctorUser1;
    private readonly Doctor _doctor1;
    private readonly User _doctorUser2;
    private readonly Doctor _doctor2;

    public AuditAndReportsTests()
    {
        var dbName = $"AuditReportsTests_{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(dbName));
        services.AddClinicAuthorization();
        services.Configure<JwtSettings>(opts =>
        {
            opts.Key = "ThisIsATestSigningKeyWithMoreThan32Chars!!";
            opts.Issuer = "TestIssuer";
            opts.Audience = "TestAudience";
            opts.ExpirationMinutes = 60;
        });
        services.Configure<ClinicSettings>(opts =>
        {
            opts.MaxBookingDaysAhead = 60;
            opts.CancelRescheduleCutoffHours = 2;
            opts.TimeZoneId = "UTC";
        });
        services.Configure<NotificationSettings>(opts =>
        {
            opts.EnableEmail = false;
            opts.EnableSms = false;
        });
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(FixedNowUtc));
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IDoctorScheduleService, DoctorScheduleService>();
        services.AddScoped<IEmailSender, EmailSender>();
        services.AddScoped<ISmsSender, SimulatedSmsSender>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IReportService, ReportService>();

        _serviceProvider = services.BuildServiceProvider();
        _db = _serviceProvider.GetRequiredService<ApplicationDbContext>();

        var hasher = _serviceProvider.GetRequiredService<IPasswordHasher<User>>();
        var specialty = new Specialty { Id = Guid.NewGuid(), Name = "General" };

        _adminUser = CreateUser("Admin", "admin@clinic.test", UserRole.Admin, hasher);
        _receptionistUser = CreateUser("Receptionist", "rec@clinic.test", UserRole.Receptionist, hasher);
        _patientUser = CreateUser("Alice Patient", "alice@clinic.test", UserRole.Patient, hasher);
        _patient = new Patient
        {
            Id = Guid.NewGuid(),
            UserId = _patientUser.Id,
            FullName = _patientUser.FullName,
            CreatedAt = new DateTime(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc)
        };

        _doctorUser1 = CreateUser("Dr. Alpha", "alpha@clinic.test", UserRole.Doctor, hasher);
        _doctor1 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser1.Id, SpecialtyId = specialty.Id };

        _doctorUser2 = CreateUser("Dr. Beta", "beta@clinic.test", UserRole.Doctor, hasher);
        _doctor2 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser2.Id, SpecialtyId = specialty.Id };

        _db.Specialties.Add(specialty);
        _db.Users.AddRange(_adminUser, _receptionistUser, _patientUser, _doctorUser1, _doctorUser2);
        _db.Patients.Add(_patient);
        _db.Doctors.AddRange(_doctor1, _doctor2);

        _db.DoctorSchedules.Add(new DoctorSchedule
        {
            Id = Guid.NewGuid(),
            DoctorId = _doctor1.Id,
            DayOfWeek = DayOfWeek.Wednesday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(14, 0),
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
    public async Task AuditLogs_CaptureLoginBookingCancelRescheduleScheduleAndRecordAccess()
    {
        var scope = _serviceProvider.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var scheduleService = scope.ServiceProvider.GetRequiredService<IDoctorScheduleService>();
        var apptService = scope.ServiceProvider.GetRequiredService<IAppointmentService>();
        var patientService = scope.ServiceProvider.GetRequiredService<IPatientService>();

       
        await authService.LoginAsync(new LoginRequestDto
        {
            Email = _patientUser.Email,
            Password = "Password123!"
        });

     
        await scheduleService.CreateScheduleAsync(_doctorUser1.Id, _doctor1.Id, new UpsertDoctorScheduleRequestDto
        {
            DayOfWeek = DayOfWeek.Thursday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(12, 0),
            AppointmentDuration = 30
        });

      
        var slot1 = new DateTime(2026, 12, 9, 9, 0, 0, DateTimeKind.Utc);
        var slot2 = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);

        var booked = await apptService.BookAppointmentAsync(_patientUser.Id, UserRole.Patient, new CreateAppointmentRequestDto
        {
            DoctorId = _doctor1.Id,
            StartTimeUtc = slot1
        });
        var rescheduled = await apptService.RescheduleAppointmentAsync(
            _patientUser.Id,
            UserRole.Patient,
            booked.Data!.AppointmentId,
            new RescheduleAppointmentRequestDto { NewStartTimeUtc = slot2 });
        await apptService.CancelAppointmentAsync(
            _patientUser.Id,
            UserRole.Patient,
            rescheduled.Data!.AppointmentId,
            new CancelAppointmentRequestDto { CancellationReason = "Plan changed" });

     
        await patientService.GetPatientByIdAsync(_patient.Id, _receptionistUser.Id);
        await patientService.GetPatientVisitHistoryAsync(_patient.Id, _receptionistUser.Id, UserRole.Receptionist);

    
        var auditController = CreateAuditLogsController(_adminUser);
        var allResult = await auditController.GetAuditLogs(new AuditLogFilterDto { Page = 1, PageSize = 50 }, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, allResult!.StatusCode);
        var paged = Assert.IsType<PagedResultDto<AuditLogItemDto>>(allResult.Value);

        var actions = paged.Items.Select(i => i.Action).ToHashSet();
        Assert.Contains("LoginSucceeded", actions);
        Assert.Contains("DoctorScheduleCreated", actions);
        Assert.Contains("AppointmentBooked", actions);
        Assert.Contains("AppointmentRescheduled", actions);
        Assert.Contains("AppointmentCancelled", actions);
        Assert.Contains("PatientRecordViewed", actions);
        Assert.Contains("PatientVisitHistoryViewed", actions);

        // Filter by action
        var filteredResult = await auditController.GetAuditLogs(new AuditLogFilterDto { Action = "AppointmentCancelled" }, CancellationToken.None) as ObjectResult;
        var filtered = Assert.IsType<PagedResultDto<AuditLogItemDto>>(filteredResult!.Value);
        Assert.Single(filtered.Items);
    }

    [Fact]
    public async Task Reports_ComputesAppointmentsPerDayBusiestDoctorsRatesAndNewPatients()
    {
        
        _db.Patients.Add(new Patient
        {
            Id = Guid.NewGuid(),
            FullName = "Walk-in New",
            PhoneNumber = "+15550001",
            CreatedAt = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc)
        });

       
        _db.Appointments.AddRange(
            new Appointment
            {
                Id = Guid.NewGuid(),
                PatientId = _patient.Id,
                DoctorId = _doctor1.Id,
                StartTime = new DateTime(2026, 12, 8, 9, 0, 0, DateTimeKind.Utc),
                EndTime = new DateTime(2026, 12, 8, 9, 30, 0, DateTimeKind.Utc),
                Status = AppointmentStatus.Completed
            },
            new Appointment
            {
                Id = Guid.NewGuid(),
                PatientId = _patient.Id,
                DoctorId = _doctor1.Id,
                StartTime = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc),
                EndTime = new DateTime(2026, 12, 8, 10, 30, 0, DateTimeKind.Utc),
                Status = AppointmentStatus.Cancelled
            },
            new Appointment
            {
                Id = Guid.NewGuid(),
                PatientId = _patient.Id,
                DoctorId = _doctor2.Id,
                StartTime = new DateTime(2026, 12, 8, 11, 0, 0, DateTimeKind.Utc),
                EndTime = new DateTime(2026, 12, 8, 11, 30, 0, DateTimeKind.Utc),
                Status = AppointmentStatus.Confirmed
            },
            new Appointment
            {
                Id = Guid.NewGuid(),
                PatientId = _patient.Id,
                DoctorId = _doctor1.Id,
                StartTime = new DateTime(2026, 12, 9, 9, 0, 0, DateTimeKind.Utc),
                EndTime = new DateTime(2026, 12, 9, 9, 30, 0, DateTimeKind.Utc),
                Status = AppointmentStatus.NoShow
            });
        await _db.SaveChangesAsync();

        var reportsController = CreateReportsController(_adminUser);
        var from = new DateOnly(2026, 12, 7);
        var to = new DateOnly(2026, 12, 10);

        var summaryResult = await reportsController.GetSummary(from, to, doctorId: null, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, summaryResult!.StatusCode);
        var summary = Assert.IsType<ClinicReportSummaryDto>(summaryResult.Value);

        Assert.Equal(4, summary.TotalAppointments);
        Assert.Equal(1, summary.CompletedAppointments);
        Assert.Equal(1, summary.CancelledAppointments);
        Assert.Equal(1, summary.NoShowAppointments);
        Assert.Equal(25.00m, summary.CancellationRatePercent);
        Assert.Equal(25.00m, summary.NoShowRatePercent);
        Assert.Equal(2, summary.NewPatientsCount);

        
        Assert.Equal(2, summary.AppointmentsPerDay.Count);
        Assert.Equal(3, summary.AppointmentsPerDay[0].TotalAppointments);
        Assert.Equal(1, summary.AppointmentsPerDay[1].TotalAppointments);
        Assert.Equal(2, summary.BusiestDoctors.Count);
        Assert.Equal(_doctor1.Id, summary.BusiestDoctors[0].DoctorId);
        Assert.Equal(3, summary.BusiestDoctors[0].TotalAppointments);

        // Filter by Doctor 2
        var doc2Summary = Assert.IsType<ClinicReportSummaryDto>(
            ((await reportsController.GetSummary(from, to, doctorId: _doctor2.Id, CancellationToken.None)) as ObjectResult)!.Value);
        Assert.Equal(1, doc2Summary.TotalAppointments);
        Assert.Equal(0m, doc2Summary.CancellationRatePercent);

        // Invalid date range -> 400
        var badRange = await reportsController.GetSummary(to, from, null, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, badRange!.StatusCode);
    }

    [Fact]
    public async Task OnlyAdmin_CanPassReportsAndAuditLogsAuthorizationPolicy()
    {
        var scope = _serviceProvider.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();

        Assert.True((await auth.AuthorizeAsync(CreatePrincipal(_adminUser), AuthorizationPolicies.CanViewReportsAndAuditLogs)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(CreatePrincipal(_receptionistUser), AuthorizationPolicies.CanViewReportsAndAuditLogs)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(CreatePrincipal(_doctorUser1), AuthorizationPolicies.CanViewReportsAndAuditLogs)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(CreatePrincipal(_patientUser), AuthorizationPolicies.CanViewReportsAndAuditLogs)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(new ClaimsPrincipal(new ClaimsIdentity()), AuthorizationPolicies.CanViewReportsAndAuditLogs)).Succeeded);
    }

    private AuditLogsController CreateAuditLogsController(User user)
    {
        var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAuditLogService>();
        return new AuditLogsController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = CreatePrincipal(user) }
            }
        };
    }

    private ReportsController CreateReportsController(User user)
    {
        var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IReportService>();
        return new ReportsController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = CreatePrincipal(user) }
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

    private static User CreateUser(string fullName, string email, UserRole role, IPasswordHasher<User> hasher)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Email = email,
            Role = role,
            IsActive = true
        };
        user.PasswordHash = hasher.HashPassword(user, "Password123!");
        return user;
    }
}
