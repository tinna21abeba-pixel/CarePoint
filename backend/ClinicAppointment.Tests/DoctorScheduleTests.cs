using System.Security.Claims;
using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Controllers;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Schedules;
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

public class DoctorScheduleTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _db;

    private readonly User _doctorUser1;
    private readonly Doctor _doctor1;
    private readonly User _doctorUser2;
    private readonly Doctor _doctor2;
    private readonly User _adminUser;
    private readonly Patient _patient;

    public DoctorScheduleTests()
    {
        var dbName = $"ScheduleTests_{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(dbName));
        services.AddClinicAuthorization();
        services.AddScoped<IDoctorScheduleService, DoctorScheduleService>();

        _serviceProvider = services.BuildServiceProvider();
        _db = _serviceProvider.GetRequiredService<ApplicationDbContext>();

        var specialty = new Specialty { Id = Guid.NewGuid(), Name = "Dermatology" };

        _doctorUser1 = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Dr. Sara",
            Email = "sara@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Doctor,
            IsActive = true
        };
        _doctor1 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser1.Id, SpecialtyId = specialty.Id };

        _doctorUser2 = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Dr. Noah",
            Email = "noah@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Doctor,
            IsActive = true
        };
        _doctor2 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser2.Id, SpecialtyId = specialty.Id };

        _adminUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Admin",
            Email = "admin@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Admin,
            IsActive = true
        };

        _patient = new Patient
        {
            Id = Guid.NewGuid(),
            UserId = null,
            FullName = "Walk-In Patient",
            PhoneNumber = "+15550199"
        };

        _db.Specialties.Add(specialty);
        _db.Users.AddRange(_doctorUser1, _doctorUser2, _adminUser);
        _db.Doctors.AddRange(_doctor1, _doctor2);
        _db.Patients.Add(_patient);
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _serviceProvider.Dispose();
    }

    [Theory]
    [InlineData(12, 0, 9, 0, 30)]   // StartTime > EndTime
    [InlineData(9, 0, 9, 0, 30)]    // StartTime == EndTime
    [InlineData(9, 0, 12, 0, 4)]    // Duration < 5
    [InlineData(9, 0, 14, 0, 241)]  // Duration > 240
    [InlineData(9, 0, 9, 20, 30)]   // Window shorter than appointment duration
    public async Task CreateSchedule_RejectsInvalidTimesAndDurations(
        int startHour, int startMin,
        int endHour, int endMin,
        int durationMinutes)
    {
        var controller = CreateController(_doctorUser1);

        var result = await controller.CreateSchedule(_doctor1.Id, new UpsertDoctorScheduleRequestDto
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(startHour, startMin),
            EndTime = new TimeOnly(endHour, endMin),
            AppointmentDuration = durationMinutes,
            IsActive = true
        }, CancellationToken.None) as ObjectResult;

        Assert.NotNull(result);
        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
    }

    [Fact]
    public async Task CreateAndUpdateSchedule_RejectsOverlap_AllowsAdjacentShifts()
    {
        var controller = CreateController(_doctorUser1);

       
        var morningResult = await controller.CreateSchedule(_doctor1.Id, new UpsertDoctorScheduleRequestDto
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(12, 0),
            AppointmentDuration = 30
        }, CancellationToken.None) as ObjectResult;

        Assert.NotNull(morningResult);
        Assert.Equal(StatusCodes.Status201Created, morningResult.StatusCode);
        var morning = Assert.IsType<DoctorScheduleResponseDto>(morningResult.Value);

       
        var overlapResult = await controller.CreateSchedule(_doctor1.Id, new UpsertDoctorScheduleRequestDto
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(11, 30),
            EndTime = new TimeOnly(14, 0),
            AppointmentDuration = 30
        }, CancellationToken.None) as ObjectResult;

        Assert.NotNull(overlapResult);
        Assert.Equal(StatusCodes.Status409Conflict, overlapResult.StatusCode);

       
        var afternoonResult = await controller.CreateSchedule(_doctor1.Id, new UpsertDoctorScheduleRequestDto
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(12, 0),
            EndTime = new TimeOnly(17, 0),
            AppointmentDuration = 30
        }, CancellationToken.None) as ObjectResult;

        Assert.NotNull(afternoonResult);
        Assert.Equal(StatusCodes.Status201Created, afternoonResult.StatusCode);

        
        var updateResult = await controller.UpdateSchedule(_doctor1.Id, morning.ScheduleId, new UpsertDoctorScheduleRequestDto
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(8, 30),
            EndTime = new TimeOnly(12, 0),
            AppointmentDuration = 30,
            IsActive = true
        }, CancellationToken.None) as ObjectResult;

        Assert.NotNull(updateResult);
        Assert.Equal(StatusCodes.Status200OK, updateResult.StatusCode);
        var updated = Assert.IsType<DoctorScheduleResponseDto>(updateResult.Value);
        Assert.Equal(new TimeOnly(8, 30), updated.StartTime);
    }

    [Fact]
    public async Task DaysOff_ValidatesDates_DetectsAffectedAppointments_AndBlocksBookingDates()
    {
        var controller = CreateController(_doctorUser1);
        var service = _serviceProvider.CreateScope().ServiceProvider.GetRequiredService<IDoctorScheduleService>();

        var futureStart = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));
        var futureEnd = futureStart.AddDays(1);

        // Invalid range (StartDate > EndDate)
        var badRange = await controller.AddDayOff(_doctor1.Id, new CreateDoctorDayOffRequestDto
        {
            StartDate = futureEnd,
            EndDate = futureStart,
            Reason = "Invalid"
        }, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, badRange!.StatusCode);

       
        var activeAppt = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = _patient.Id,
            DoctorId = _doctor1.Id,
            StartTime = futureStart.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
            EndTime = futureStart.ToDateTime(new TimeOnly(10, 30), DateTimeKind.Utc),
            Status = AppointmentStatus.Confirmed
        };
        var cancelledAppt = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = _patient.Id,
            DoctorId = _doctor1.Id,
            StartTime = futureStart.ToDateTime(new TimeOnly(11, 0), DateTimeKind.Utc),
            EndTime = futureStart.ToDateTime(new TimeOnly(11, 30), DateTimeKind.Utc),
            Status = AppointmentStatus.Cancelled
        };
        _db.Appointments.AddRange(activeAppt, cancelledAppt);
        await _db.SaveChangesAsync();

        var addResult = await controller.AddDayOff(_doctor1.Id, new CreateDoctorDayOffRequestDto
        {
            StartDate = futureStart,
            EndDate = futureEnd,
            Reason = "Medical conference"
        }, CancellationToken.None) as ObjectResult;

        Assert.NotNull(addResult);
        Assert.Equal(StatusCodes.Status201Created, addResult.StatusCode);
        var dayOff = Assert.IsType<DoctorDayOffResponseDto>(addResult.Value);
        Assert.Single(dayOff.AffectedAppointments);
        Assert.Equal(activeAppt.Id, dayOff.AffectedAppointments[0].AppointmentId);

       
        var overlapDayOff = await controller.AddDayOff(_doctor1.Id, new CreateDoctorDayOffRequestDto
        {
            StartDate = futureEnd,
            EndDate = futureEnd.AddDays(2),
            Reason = "Overlap"
        }, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status409Conflict, overlapDayOff!.StatusCode);

        
        Assert.True(await service.IsDoctorOnDayOffAsync(_doctor1.Id, futureStart));
        Assert.True(await service.IsDoctorOnDayOffAsync(_doctor1.Id, futureEnd));
        Assert.False(await service.IsDoctorOnDayOffAsync(_doctor1.Id, futureEnd.AddDays(1)));
    }

    [Fact]
    public async Task DailyAndWeeklyAgenda_ReturnsSchedulesDaysOffAndNonCancelledAppointments()
    {
        var controller = CreateController(_doctorUser1);
        var targetDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3));

        await controller.CreateSchedule(_doctor1.Id, new UpsertDoctorScheduleRequestDto
        {
            DayOfWeek = targetDate.DayOfWeek,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(13, 0),
            AppointmentDuration = 30
        }, CancellationToken.None);

        var confirmed = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = _patient.Id,
            DoctorId = _doctor1.Id,
            StartTime = targetDate.ToDateTime(new TimeOnly(9, 30), DateTimeKind.Utc),
            EndTime = targetDate.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
            Status = AppointmentStatus.Confirmed,
            VisitReason = "Skin rash"
        };
        var cancelled = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = _patient.Id,
            DoctorId = _doctor1.Id,
            StartTime = targetDate.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
            EndTime = targetDate.ToDateTime(new TimeOnly(10, 30), DateTimeKind.Utc),
            Status = AppointmentStatus.Cancelled
        };
        _db.Appointments.AddRange(confirmed, cancelled);
        await _db.SaveChangesAsync();

        var dailyResult = await controller.GetDailyAgenda(_doctor1.Id, targetDate, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, dailyResult!.StatusCode);
        var daily = Assert.IsType<DoctorDailyAgendaDto>(dailyResult.Value);
        Assert.Single(daily.WorkingSchedules);
        Assert.Single(daily.Appointments);
        Assert.Equal(confirmed.Id, daily.Appointments[0].AppointmentId);

        var weeklyResult = await controller.GetWeeklyAgenda(_doctor1.Id, targetDate, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, weeklyResult!.StatusCode);
        var weekly = Assert.IsType<DoctorWeeklyAgendaDto>(weeklyResult.Value);
        Assert.Equal(7, weekly.Days.Count);
        Assert.Single(weekly.Days[0].Appointments);
    }

    [Fact]
    public async Task Authorization_DoctorCanOnlyManageOwnSchedule_AdminCanManageAll()
    {
        var doc1Controller = CreateController(_doctorUser1);
        var adminController = CreateController(_adminUser);

        var forbiddenResult = await doc1Controller.GetSchedules(_doctor2.Id, false, CancellationToken.None);
        Assert.IsType<ForbidResult>(forbiddenResult);

        var adminAllowed = await adminController.CreateSchedule(_doctor2.Id, new UpsertDoctorScheduleRequestDto
        {
            DayOfWeek = DayOfWeek.Tuesday,
            StartTime = new TimeOnly(10, 0),
            EndTime = new TimeOnly(14, 0),
            AppointmentDuration = 30
        }, CancellationToken.None) as ObjectResult;

        Assert.NotNull(adminAllowed);
        Assert.Equal(StatusCodes.Status201Created, adminAllowed.StatusCode);
    }

    private DoctorSchedulesController CreateController(User user)
    {
        var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IDoctorScheduleService>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        return new DoctorSchedulesController(service, auth)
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
