using System.Security.Claims;
using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Controllers;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Availability;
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

public class AvailabilityTests : IDisposable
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

    // Fixed reference time: Monday 2026-12-07 09:45:00 UTC
    private static readonly DateTimeOffset FixedNowUtc = new(2026, 12, 7, 9, 45, 0, TimeSpan.Zero);
    private static readonly DateOnly TodayDate = new(2026, 12, 7); // Monday
    private static readonly DateOnly NextMonday = new(2026, 12, 14); // Monday

    private readonly User _patientUserA;
    private readonly Patient _patientA;
    private readonly Patient _dependentOfA;
    private readonly User _patientUserB;
    private readonly Patient _patientB;
    private readonly User _doctorUser1;
    private readonly Doctor _doctor1;
    private readonly User _doctorUser2;
    private readonly Doctor _doctor2;

    public AvailabilityTests()
    {
        var dbName = $"AvailabilityTests_{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(dbName));
        services.AddClinicAuthorization();
        services.Configure<ClinicSettings>(opts =>
        {
            opts.MaxBookingDaysAhead = 60;
            opts.TimeZoneId = "UTC";
        });
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(FixedNowUtc));
        services.AddScoped<IAvailabilityService, AvailabilityService>();

        _serviceProvider = services.BuildServiceProvider();
        _db = _serviceProvider.GetRequiredService<ApplicationDbContext>();

        var specialty = new Specialty { Id = Guid.NewGuid(), Name = "Internal Medicine" };

        _patientUserA = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Patient A",
            Email = "pa@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Patient,
            IsActive = true
        };
        _patientA = new Patient { Id = Guid.NewGuid(), UserId = _patientUserA.Id, FullName = _patientUserA.FullName };
        _dependentOfA = new Patient { Id = Guid.NewGuid(), UserId = null, FullName = "Dependent A" };

        _patientUserB = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Patient B",
            Email = "pb@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Patient,
            IsActive = true
        };
        _patientB = new Patient { Id = Guid.NewGuid(), UserId = _patientUserB.Id, FullName = _patientUserB.FullName };

        _doctorUser1 = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Dr. One",
            Email = "d1@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Doctor,
            IsActive = true
        };
        _doctor1 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser1.Id, SpecialtyId = specialty.Id };

        _doctorUser2 = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Dr. Two",
            Email = "d2@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Doctor,
            IsActive = true
        };
        _doctor2 = new Doctor { Id = Guid.NewGuid(), UserId = _doctorUser2.Id, SpecialtyId = specialty.Id };

        
        var morningShift = new DoctorSchedule
        {
            Id = Guid.NewGuid(),
            DoctorId = _doctor1.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(11, 0),
            AppointmentDuration = 30,
            IsActive = true
        };
        var afternoonShift = new DoctorSchedule
        {
            Id = Guid.NewGuid(),
            DoctorId = _doctor1.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(14, 0),
            EndTime = new TimeOnly(15, 15),
            AppointmentDuration = 30,
            IsActive = true
        };

        _db.Specialties.Add(specialty);
        _db.Users.AddRange(_patientUserA, _patientUserB, _doctorUser1, _doctorUser2);
        _db.Patients.AddRange(_patientA, _dependentOfA, _patientB);
        _db.Dependents.Add(new Dependent
        {
            Id = Guid.NewGuid(),
            GuardianPatientId = _patientA.Id,
            DependentPatientId = _dependentOfA.Id,
            Relationship = "Child"
        });
        _db.Doctors.AddRange(_doctor1, _doctor2);
        _db.DoctorSchedules.AddRange(morningShift, afternoonShift);
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _serviceProvider.Dispose();
    }

    [Fact]
    public async Task GetAvailableSlots_CalculatesWorkingHoursAndRespectsRemainderDuration()
    {
        var controller = CreateController(user: null);

        
        var result = await controller.GetAvailableSlots(_doctor1.Id, NextMonday) as ObjectResult;

        Assert.NotNull(result);
        Assert.Equal(StatusCodes.Status200OK, result.StatusCode);
        var dto = Assert.IsType<AvailableSlotsResponseDto>(result.Value);
        Assert.Equal(6, dto.Slots.Count);
        Assert.Equal(new TimeOnly(9, 0), TimeOnly.FromDateTime(dto.Slots[0].StartTimeUtc));
        Assert.Equal(new TimeOnly(10, 30), TimeOnly.FromDateTime(dto.Slots[3].StartTimeUtc));
        Assert.Equal(new TimeOnly(14, 0), TimeOnly.FromDateTime(dto.Slots[4].StartTimeUtc));
        Assert.Equal(new TimeOnly(14, 30), TimeOnly.FromDateTime(dto.Slots[5].StartTimeUtc));
    }

    [Fact]
    public async Task GetAvailableSlots_ExcludesDoctorActiveAppointments_ButAllowsCancelledSlots()
    {
        _db.Appointments.AddRange(
            new Appointment
            {
                Id = Guid.NewGuid(),
                PatientId = _patientB.Id,
                DoctorId = _doctor1.Id,
                StartTime = NextMonday.ToDateTime(new TimeOnly(9, 30), DateTimeKind.Utc),
                EndTime = NextMonday.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
                Status = AppointmentStatus.Confirmed
            },
            new Appointment
            {
                Id = Guid.NewGuid(),
                PatientId = _patientB.Id,
                DoctorId = _doctor1.Id,
                StartTime = NextMonday.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
                EndTime = NextMonday.ToDateTime(new TimeOnly(10, 30), DateTimeKind.Utc),
                Status = AppointmentStatus.Cancelled
            });
        await _db.SaveChangesAsync();

        var controller = CreateController(user: null);
        var result = await controller.GetAvailableSlots(_doctor1.Id, NextMonday) as ObjectResult;
        var dto = Assert.IsType<AvailableSlotsResponseDto>(result!.Value);

        
        Assert.DoesNotContain(dto.Slots, s => s.StartTimeUtc.Hour == 9 && s.StartTimeUtc.Minute == 30);
        Assert.Contains(dto.Slots, s => s.StartTimeUtc.Hour == 10 && s.StartTimeUtc.Minute == 0);
        Assert.Equal(5, dto.Slots.Count);
    }

    [Fact]
    public async Task GetAvailableSlots_ExcludesOverlappingPatientAppointmentsWithDifferentDoctor()
    {
        // Patient A already has an appointment with Doctor 2 from 10:00 to 10:45
        _db.Appointments.Add(new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = _patientA.Id,
            DoctorId = _doctor2.Id,
            StartTime = NextMonday.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
            EndTime = NextMonday.ToDateTime(new TimeOnly(10, 45), DateTimeKind.Utc),
            Status = AppointmentStatus.Confirmed
        });
        await _db.SaveChangesAsync();

        var patientAController = CreateController(_patientUserA);
        var resultA = await patientAController.GetAvailableSlots(_doctor1.Id, NextMonday) as ObjectResult;
        var dtoA = Assert.IsType<AvailableSlotsResponseDto>(resultA!.Value);

        // Both 10:00-10:30 and 10:30-11:00 overlap 10:00-10:45 -> excluded for Patient A
        Assert.DoesNotContain(dtoA.Slots, s => s.StartTimeUtc.Hour == 10 && s.StartTimeUtc.Minute == 0);
        Assert.DoesNotContain(dtoA.Slots, s => s.StartTimeUtc.Hour == 10 && s.StartTimeUtc.Minute == 30);
        Assert.Equal(4, dtoA.Slots.Count);

        
        var patientBController = CreateController(_patientUserB);
        var resultB = await patientBController.GetAvailableSlots(_doctor1.Id, NextMonday) as ObjectResult;
        var dtoB = Assert.IsType<AvailableSlotsResponseDto>(resultB!.Value);
        Assert.Equal(6, dtoB.Slots.Count);
    }

    [Fact]
    public async Task GetAvailableSlots_ReturnsNoSlotsOnDoctorDayOff()
    {
        _db.DoctorDaysOff.Add(new DoctorDayOff
        {
            Id = Guid.NewGuid(),
            DoctorId = _doctor1.Id,
            StartDate = NextMonday,
            EndDate = NextMonday.AddDays(1),
            Reason = "Annual leave"
        });
        await _db.SaveChangesAsync();

        var controller = CreateController(user: null);
        var result = await controller.GetAvailableSlots(_doctor1.Id, NextMonday) as ObjectResult;
        var dto = Assert.IsType<AvailableSlotsResponseDto>(result!.Value);

        Assert.True(dto.IsDayOff);
        Assert.Equal("Annual leave", dto.UnavailableReason);
        Assert.Empty(dto.Slots);
    }

    [Fact]
    public async Task GetAvailableSlots_EnforcesPastTimeAnd60DayBookingLimit()
    {
        var controller = CreateController(user: null);

        
        var pastResult = await controller.GetAvailableSlots(_doctor1.Id, TodayDate.AddDays(-1)) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, pastResult!.StatusCode);

       
        var todayResult = await controller.GetAvailableSlots(_doctor1.Id, TodayDate) as ObjectResult;
        var todayDto = Assert.IsType<AvailableSlotsResponseDto>(todayResult!.Value);
        Assert.Equal(4, todayDto.Slots.Count);
        Assert.All(todayDto.Slots, s => Assert.True(s.StartTimeUtc > FixedNowUtc.UtcDateTime));

   
        var day60 = TodayDate.AddDays(60);
        var day60Result = await controller.GetAvailableSlots(_doctor1.Id, day60) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, day60Result!.StatusCode);

        
        var day61 = TodayDate.AddDays(61);
        var day61Result = await controller.GetAvailableSlots(_doctor1.Id, day61) as ObjectResult;
        Assert.Equal(StatusCodes.Status400BadRequest, day61Result!.StatusCode);
    }

    [Fact]
    public async Task GetAvailableSlots_ProtectsPatientIdPrivacy_AllowsOwnDependent()
    {
        var patientAController = CreateController(_patientUserA);

        // Patient A cannot query Patient B's availability
        var forbidden = await patientAController.GetAvailableSlots(_doctor1.Id, NextMonday, _patientB.Id);
        Assert.IsType<ForbidResult>(forbidden);

        // Patient A CAN query their own dependent's availability
        var allowed = await patientAController.GetAvailableSlots(_doctor1.Id, NextMonday, _dependentOfA.Id) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, allowed!.StatusCode);
    }

    private AvailabilityController CreateController(User? user)
    {
        var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAvailabilityService>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();

        var identity = user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role.ToString())
                },
                "TestAuth");

        return new AvailabilityController(service, auth)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            }
        };
    }
}
