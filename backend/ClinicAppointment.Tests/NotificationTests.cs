using System.Security.Claims;
using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Controllers;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Appointments;
using ClinicAppointment.Api.DTOs.Notifications;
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

public class NotificationTests : IDisposable
{
    private sealed class MutableTimeProvider : TimeProvider
    {
        public DateTimeOffset CurrentUtcNow { get; set; }

        public MutableTimeProvider(DateTimeOffset initialUtcNow)
        {
            CurrentUtcNow = initialUtcNow;
        }

        public override DateTimeOffset GetUtcNow() => CurrentUtcNow;
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<(string Email, string Subject, string Body)> SentEmails { get; } = new();

        public Task<bool> SendEmailAsync(
            string recipientEmail,
            string subject,
            string body,
            CancellationToken cancellationToken = default)
        {
            SentEmails.Add((recipientEmail, subject, body));
            return Task.FromResult(true);
        }
    }

    private sealed class RecordingSmsSender : ISmsSender
    {
        public List<(string PhoneNumber, string Message)> SentSms { get; } = new();

        public Task<bool> SendSmsAsync(
            string phoneNumber,
            string message,
            CancellationToken cancellationToken = default)
        {
            SentSms.Add((phoneNumber, message));
            return Task.FromResult(true);
        }
    }

    // Monday 2026-12-07 09:00:00 UTC
    private static readonly DateTimeOffset StartNowUtc = new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);

    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _db;
    private readonly MutableTimeProvider _timeProvider;
    private readonly RecordingEmailSender _emailRecorder;
    private readonly RecordingSmsSender _smsRecorder;

    private readonly User _patientUserA;
    private readonly Patient _patientA;
    private readonly User _patientUserB;
    private readonly Patient _patientB;
    private readonly Patient _walkInPatient;
    private readonly User _doctorUser;
    private readonly Doctor _doctor;
    private readonly User _receptionistUser;

    public NotificationTests()
    {
        var dbName = $"NotificationTests_{Guid.NewGuid()}";
        _timeProvider = new MutableTimeProvider(StartNowUtc);
        _emailRecorder = new RecordingEmailSender();
        _smsRecorder = new RecordingSmsSender();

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
        services.AddSingleton<TimeProvider>(_timeProvider);
        services.AddSingleton<IEmailSender>(_emailRecorder);
        services.AddSingleton<ISmsSender>(_smsRecorder);
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAppointmentService, AppointmentService>();

        _serviceProvider = services.BuildServiceProvider();
        _db = _serviceProvider.GetRequiredService<ApplicationDbContext>();

        var specialty = new Specialty { Id = Guid.NewGuid(), Name = "Pediatrics" };

        _patientUserA = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Alice Patient",
            Email = "alice@clinic.test",
            PhoneNumber = "+251911000010",
            PasswordHash = "hash",
            Role = UserRole.Patient,
            IsActive = true
        };
        _patientA = new Patient
        {
            Id = Guid.NewGuid(),
            UserId = _patientUserA.Id,
            FullName = _patientUserA.FullName,
            PhoneNumber = _patientUserA.PhoneNumber
        };

        _patientUserB = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Bob Patient",
            Email = "bob@clinic.test",
            PhoneNumber = "+251911000020",
            PasswordHash = "hash",
            Role = UserRole.Patient,
            IsActive = true
        };
        _patientB = new Patient
        {
            Id = Guid.NewGuid(),
            UserId = _patientUserB.Id,
            FullName = _patientUserB.FullName,
            PhoneNumber = _patientUserB.PhoneNumber
        };

        _walkInPatient = new Patient
        {
            Id = Guid.NewGuid(),
            UserId = null,
            FullName = "Walk-In SMS Only",
            PhoneNumber = "+251911000099"
        };

        _doctorUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Dr. Selam",
            Email = "selam@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Doctor,
            IsActive = true
        };
        _doctor = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser.Id, SpecialtyId = specialty.Id };

        _receptionistUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Reception",
            Email = "rec@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Receptionist,
            IsActive = true
        };

        _db.Specialties.Add(specialty);
        _db.Users.AddRange(_patientUserA, _patientUserB, _doctorUser, _receptionistUser);
        _db.Patients.AddRange(_patientA, _patientB, _walkInPatient);
        _db.Doctors.Add(_doctor);

        // Doctor works Wednesday & Friday 09:00 - 13:00
        _db.DoctorSchedules.AddRange(
            new DoctorSchedule
            {
                Id = Guid.NewGuid(),
                DoctorId = _doctor.Id,
                DayOfWeek = DayOfWeek.Wednesday,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(13, 0),
                AppointmentDuration = 30,
                IsActive = true
            },
            new DoctorSchedule
            {
                Id = Guid.NewGuid(),
                DoctorId = _doctor.Id,
                DayOfWeek = DayOfWeek.Friday,
                StartTime = new TimeOnly(9, 0),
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
    public async Task Booking_SendsConfirmationEmailAndSms_AndDispatches24HourReminderWhenDue()
    {
        // Book for Wednesday 2026-12-09 10:00 UTC (49 hours from StartNowUtc)
        var wednesdaySlot = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);
        var apptService = _serviceProvider.CreateScope().ServiceProvider.GetRequiredService<IAppointmentService>();

        var bookResult = await apptService.BookAppointmentAsync(
            _patientUserA.Id,
            UserRole.Patient,
            new CreateAppointmentRequestDto
            {
                DoctorId = _doctor.Id,
                StartTimeUtc = wednesdaySlot,
                VisitReason = "Checkup"
            });

        Assert.True(bookResult.Succeeded);
        var apptId = bookResult.Data!.AppointmentId;

        // Immediate Email + SMS booking confirmations sent
        Assert.Single(_emailRecorder.SentEmails);
        Assert.Single(_smsRecorder.SentSms);
        Assert.Equal("alice@clinic.test", _emailRecorder.SentEmails[0].Email);
        Assert.Equal("+251911000010", _smsRecorder.SentSms[0].PhoneNumber);

        // 24h reminders are scheduled as Pending at 2026-12-08 10:00 UTC
        var reminders = await _db.Notifications
            .AsNoTracking()
            .Where(n => n.AppointmentId == apptId && n.Type == NotificationType.Reminder24Hour)
            .ToListAsync();
        Assert.Equal(2, reminders.Count);
        Assert.All(reminders, r =>
        {
            Assert.Equal(NotificationStatus.Pending, r.Status);
            Assert.Equal(wednesdaySlot.AddHours(-24), r.ScheduledAt);
        });

        // Before 24h cutoff -> ProcessDueNotificationsAsync sends nothing
        var earlyRun = await _serviceProvider.CreateScope().ServiceProvider
            .GetRequiredService<INotificationService>()
            .ProcessDueNotificationsAsync();
        Assert.Equal(0, earlyRun.ProcessedCount);

        // Advance time to exactly 24h before appointment -> both Email and SMS reminders sent
        _timeProvider.CurrentUtcNow = new DateTimeOffset(wednesdaySlot.AddHours(-24), TimeSpan.Zero);
        var dueRun = await _serviceProvider.CreateScope().ServiceProvider
            .GetRequiredService<INotificationService>()
            .ProcessDueNotificationsAsync();

        Assert.Equal(2, dueRun.ProcessedCount);
        Assert.Equal(2, dueRun.SentCount);
        Assert.Equal(2, _emailRecorder.SentEmails.Count);
        Assert.Equal(2, _smsRecorder.SentSms.Count);
    }

    [Fact]
    public async Task Cancellation_SendsNotificationsAndCancelsPending24HourReminders()
    {
        var wednesdaySlot = new DateTime(2026, 12, 9, 11, 0, 0, DateTimeKind.Utc);
        var bookResult = await _serviceProvider.CreateScope().ServiceProvider
            .GetRequiredService<IAppointmentService>()
            .BookAppointmentAsync(_patientUserA.Id, UserRole.Patient, new CreateAppointmentRequestDto
            {
                DoctorId = _doctor.Id,
                StartTimeUtc = wednesdaySlot
            });

        var apptId = bookResult.Data!.AppointmentId;

        var cancelResult = await _serviceProvider.CreateScope().ServiceProvider
            .GetRequiredService<IAppointmentService>()
            .CancelAppointmentAsync(_doctorUser.Id, UserRole.Doctor, apptId, new CancelAppointmentRequestDto
            {
                CancellationReason = "Emergency surgery"
            });

        Assert.True(cancelResult.Succeeded);

        // Cancellation Email + SMS sent with doctor's reason
        Assert.Equal(2, _emailRecorder.SentEmails.Count);
        Assert.Equal(2, _smsRecorder.SentSms.Count);
        Assert.Contains("Emergency surgery", _emailRecorder.SentEmails[1].Body);
        Assert.Contains("Emergency surgery", _smsRecorder.SentSms[1].Message);

        // Pending 24h reminders were cancelled
        var reminders = await _db.Notifications
            .AsNoTracking()
            .Where(n => n.AppointmentId == apptId && n.Type == NotificationType.Reminder24Hour)
            .ToListAsync();
        Assert.Equal(2, reminders.Count);
        Assert.All(reminders, r => Assert.Equal(NotificationStatus.Cancelled, r.Status));
    }

    [Fact]
    public async Task Reschedule_CancelsOldReminders_SendsRescheduleAlerts_AndSchedulesNewReminders()
    {
        var wednesdaySlot = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);
        var fridaySlot = new DateTime(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);

        var bookResult = await _serviceProvider.CreateScope().ServiceProvider
            .GetRequiredService<IAppointmentService>()
            .BookAppointmentAsync(_patientUserA.Id, UserRole.Patient, new CreateAppointmentRequestDto
            {
                DoctorId = _doctor.Id,
                StartTimeUtc = wednesdaySlot
            });

        var oldApptId = bookResult.Data!.AppointmentId;

        var rescheduleResult = await _serviceProvider.CreateScope().ServiceProvider
            .GetRequiredService<IAppointmentService>()
            .RescheduleAppointmentAsync(_patientUserA.Id, UserRole.Patient, oldApptId, new RescheduleAppointmentRequestDto
            {
                NewStartTimeUtc = fridaySlot
            });

        Assert.True(rescheduleResult.Succeeded);
        var newApptId = rescheduleResult.Data!.AppointmentId;

        // Old appointment reminders are Cancelled
        var oldReminders = await _db.Notifications
            .AsNoTracking()
            .Where(n => n.AppointmentId == oldApptId && n.Type == NotificationType.Reminder24Hour)
            .ToListAsync();
        Assert.All(oldReminders, r => Assert.Equal(NotificationStatus.Cancelled, r.Status));

        // New appointment has Sent Reschedule notifications + Pending 24h reminders
        var newReschedules = await _db.Notifications
            .AsNoTracking()
            .Where(n => n.AppointmentId == newApptId && n.Type == NotificationType.Reschedule)
            .ToListAsync();
        Assert.Equal(2, newReschedules.Count);
        Assert.All(newReschedules, r => Assert.Equal(NotificationStatus.Sent, r.Status));

        var newReminders = await _db.Notifications
            .AsNoTracking()
            .Where(n => n.AppointmentId == newApptId && n.Type == NotificationType.Reminder24Hour)
            .ToListAsync();
        Assert.Equal(2, newReminders.Count);
        Assert.All(newReminders, r => Assert.Equal(NotificationStatus.Pending, r.Status));
    }

    [Fact]
    public async Task WalkInPatient_UsesSimulatedSmsWithoutRequiringEmail()
    {
        var wednesdaySlot = new DateTime(2026, 12, 9, 9, 30, 0, DateTimeKind.Utc);
        var bookResult = await _serviceProvider.CreateScope().ServiceProvider
            .GetRequiredService<IAppointmentService>()
            .BookAppointmentAsync(_receptionistUser.Id, UserRole.Receptionist, new CreateAppointmentRequestDto
            {
                PatientId = _walkInPatient.Id,
                DoctorId = _doctor.Id,
                StartTimeUtc = wednesdaySlot
            });

        Assert.True(bookResult.Succeeded);
        Assert.Empty(_emailRecorder.SentEmails);
        Assert.Single(_smsRecorder.SentSms);
        Assert.Equal("+251911000099", _smsRecorder.SentSms[0].PhoneNumber);

        // SimulatedSmsSender itself succeeds when invoked directly
        var simulatedSms = new SimulatedSmsSender(
            Microsoft.Extensions.Options.Options.Create(new NotificationSettings { EnableSms = true, SmsProvider = "Simulated" }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<SimulatedSmsSender>.Instance);
        Assert.True(await simulatedSms.SendSmsAsync("+251911000099", "Test simulated SMS"));
    }

    [Fact]
    public async Task NotificationsController_EnforcesOwnershipOnAppointmentNotifications()
    {
        var wednesdaySlot = new DateTime(2026, 12, 9, 9, 0, 0, DateTimeKind.Utc);
        var bookResult = await _serviceProvider.CreateScope().ServiceProvider
            .GetRequiredService<IAppointmentService>()
            .BookAppointmentAsync(_patientUserA.Id, UserRole.Patient, new CreateAppointmentRequestDto
            {
                DoctorId = _doctor.Id,
                StartTimeUtc = wednesdaySlot
            });
        var apptId = bookResult.Data!.AppointmentId;

        var patientAController = CreateController(_patientUserA);
        var ownList = await patientAController.GetMyNotifications(CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, ownList!.StatusCode);
        Assert.Equal(4, Assert.IsAssignableFrom<IReadOnlyList<NotificationResponseDto>>(ownList.Value).Count);

        var patientBController = CreateController(_patientUserB);
        var forbidden = await patientBController.GetByAppointment(apptId, CancellationToken.None);
        Assert.IsType<ForbidResult>(forbidden);
    }

    private NotificationsController CreateController(User user)
    {
        var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        return new NotificationsController(service, auth)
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
