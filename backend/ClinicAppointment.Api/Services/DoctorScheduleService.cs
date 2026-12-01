using System.Text.Json;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Schedules;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Services;

public class DoctorScheduleService : IDoctorScheduleService
{
    private readonly ApplicationDbContext _context;

    public DoctorScheduleService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<Guid>> GetDoctorIdByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var doctorId = await _context.Doctors
            .AsNoTracking()
            .Where(d => d.UserId == userId)
            .Select(d => (Guid?)d.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (doctorId is null)
        {
            return ServiceResult<Guid>.Failure(
                StatusCodes.Status404NotFound,
                "Doctor profile not found.");
        }

        return ServiceResult<Guid>.Success(StatusCodes.Status200OK, doctorId.Value);
    }

    public async Task<ServiceResult<IReadOnlyList<DoctorScheduleResponseDto>>> GetSchedulesAsync(
        Guid doctorId,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        if (!await DoctorExistsAsync(doctorId, cancellationToken))
        {
            return ServiceResult<IReadOnlyList<DoctorScheduleResponseDto>>.Failure(
                StatusCodes.Status404NotFound,
                "Doctor not found.");
        }

        var query = _context.DoctorSchedules
            .AsNoTracking()
            .Where(s => s.DoctorId == doctorId);

        if (!includeInactive)
        {
            query = query.Where(s => s.IsActive);
        }

        var schedules = await query
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .Select(s => MapToScheduleDto(s))
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<DoctorScheduleResponseDto>>.Success(
            StatusCodes.Status200OK,
            schedules);
    }

    public async Task<ServiceResult<DoctorScheduleResponseDto>> CreateScheduleAsync(
        Guid callerUserId,
        Guid doctorId,
        UpsertDoctorScheduleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!await DoctorExistsAsync(doctorId, cancellationToken))
        {
            return ServiceResult<DoctorScheduleResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Doctor not found.");
        }

        var validationError = ValidateScheduleInput(request);
        if (validationError is not null)
        {
            return ServiceResult<DoctorScheduleResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                validationError);
        }

        if (request.IsActive &&
            await HasOverlappingScheduleAsync(doctorId, request, excludeScheduleId: null, cancellationToken))
        {
            return ServiceResult<DoctorScheduleResponseDto>.Failure(
                StatusCodes.Status409Conflict,
                "This schedule overlaps with an existing active working schedule on the same day.");
        }

        var schedule = new DoctorSchedule
        {
            Id = Guid.NewGuid(),
            DoctorId = doctorId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            AppointmentDuration = request.AppointmentDuration,
            IsActive = request.IsActive
        };

        _context.DoctorSchedules.Add(schedule);
        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            "DoctorScheduleCreated",
            nameof(DoctorSchedule),
            schedule.Id,
            new { doctorId, dayOfWeek = schedule.DayOfWeek.ToString(), startTime = schedule.StartTime.ToString(), endTime = schedule.EndTime.ToString(), schedule.AppointmentDuration }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<DoctorScheduleResponseDto>.Success(
            StatusCodes.Status201Created,
            MapToScheduleDto(schedule));
    }

    public async Task<ServiceResult<DoctorScheduleResponseDto>> UpdateScheduleAsync(
        Guid callerUserId,
        Guid doctorId,
        Guid scheduleId,
        UpsertDoctorScheduleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var schedule = await _context.DoctorSchedules
            .FirstOrDefaultAsync(s => s.Id == scheduleId && s.DoctorId == doctorId, cancellationToken);

        if (schedule is null)
        {
            return ServiceResult<DoctorScheduleResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Schedule not found.");
        }

        var validationError = ValidateScheduleInput(request);
        if (validationError is not null)
        {
            return ServiceResult<DoctorScheduleResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                validationError);
        }

        if (request.IsActive &&
            await HasOverlappingScheduleAsync(doctorId, request, excludeScheduleId: scheduleId, cancellationToken))
        {
            return ServiceResult<DoctorScheduleResponseDto>.Failure(
                StatusCodes.Status409Conflict,
                "This schedule overlaps with an existing active working schedule on the same day.");
        }

        schedule.DayOfWeek = request.DayOfWeek;
        schedule.StartTime = request.StartTime;
        schedule.EndTime = request.EndTime;
        schedule.AppointmentDuration = request.AppointmentDuration;
        schedule.IsActive = request.IsActive;

        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            "DoctorScheduleUpdated",
            nameof(DoctorSchedule),
            schedule.Id,
            new { doctorId, dayOfWeek = schedule.DayOfWeek.ToString(), startTime = schedule.StartTime.ToString(), endTime = schedule.EndTime.ToString(), schedule.AppointmentDuration, schedule.IsActive }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<DoctorScheduleResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToScheduleDto(schedule));
    }

    public async Task<ServiceResult<bool>> DeleteScheduleAsync(
        Guid callerUserId,
        Guid doctorId,
        Guid scheduleId,
        CancellationToken cancellationToken = default)
    {
        var schedule = await _context.DoctorSchedules
            .FirstOrDefaultAsync(s => s.Id == scheduleId && s.DoctorId == doctorId, cancellationToken);

        if (schedule is null)
        {
            return ServiceResult<bool>.Failure(
                StatusCodes.Status404NotFound,
                "Schedule not found.");
        }

        _context.DoctorSchedules.Remove(schedule);
        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            "DoctorScheduleDeleted",
            nameof(DoctorSchedule),
            schedule.Id,
            new { doctorId, dayOfWeek = schedule.DayOfWeek.ToString() }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(StatusCodes.Status200OK, true);
    }

    public async Task<ServiceResult<IReadOnlyList<DoctorDayOffResponseDto>>> GetDaysOffAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default)
    {
        if (!await DoctorExistsAsync(doctorId, cancellationToken))
        {
            return ServiceResult<IReadOnlyList<DoctorDayOffResponseDto>>.Failure(
                StatusCodes.Status404NotFound,
                "Doctor not found.");
        }

        var daysOff = await _context.DoctorDaysOff
            .AsNoTracking()
            .Where(d => d.DoctorId == doctorId)
            .OrderBy(d => d.StartDate)
            .Select(d => new DoctorDayOffResponseDto
            {
                DayOffId = d.Id,
                DoctorId = d.DoctorId,
                StartDate = d.StartDate,
                EndDate = d.EndDate,
                Reason = d.Reason,
                CreatedAt = d.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<DoctorDayOffResponseDto>>.Success(
            StatusCodes.Status200OK,
            daysOff);
    }

    public async Task<ServiceResult<DoctorDayOffResponseDto>> AddDayOffAsync(
        Guid callerUserId,
        Guid doctorId,
        CreateDoctorDayOffRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!await DoctorExistsAsync(doctorId, cancellationToken))
        {
            return ServiceResult<DoctorDayOffResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Doctor not found.");
        }

        if (request.StartDate > request.EndDate)
        {
            return ServiceResult<DoctorDayOffResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Start date cannot be after end date.");
        }

        var todayUtc = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.EndDate < todayUtc)
        {
            return ServiceResult<DoctorDayOffResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Cannot add a day off completely in the past.");
        }

        var overlapsExistingDayOff = await _context.DoctorDaysOff
            .AsNoTracking()
            .AnyAsync(d =>
                d.DoctorId == doctorId &&
                d.StartDate <= request.EndDate &&
                request.StartDate <= d.EndDate,
                cancellationToken);

        if (overlapsExistingDayOff)
        {
            return ServiceResult<DoctorDayOffResponseDto>.Failure(
                StatusCodes.Status409Conflict,
                "This day-off range overlaps with an existing day off.");
        }

        var rangeStartUtc = request.StartDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var rangeEndExclusiveUtc = request.EndDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var affectedAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.DoctorId == doctorId &&
                (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.CheckedIn) &&
                a.StartTime < rangeEndExclusiveUtc &&
                a.EndTime > rangeStartUtc)
            .OrderBy(a => a.StartTime)
            .Select(a => new AffectedAppointmentSummaryDto
            {
                AppointmentId = a.Id,
                PatientId = a.PatientId,
                PatientName = a.Patient.FullName ?? (a.Patient.User != null ? a.Patient.User.FullName : string.Empty),
                StartTimeUtc = a.StartTime,
                EndTimeUtc = a.EndTime,
                Status = a.Status
            })
            .ToListAsync(cancellationToken);

        var dayOff = new DoctorDayOff
        {
            Id = Guid.NewGuid(),
            DoctorId = doctorId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.DoctorDaysOff.Add(dayOff);
        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            "DoctorDayOffAdded",
            nameof(DoctorDayOff),
            dayOff.Id,
            new { doctorId, startDate = dayOff.StartDate.ToString("yyyy-MM-dd"), endDate = dayOff.EndDate.ToString("yyyy-MM-dd"), affectedCount = affectedAppointments.Count }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<DoctorDayOffResponseDto>.Success(
            StatusCodes.Status201Created,
            new DoctorDayOffResponseDto
            {
                DayOffId = dayOff.Id,
                DoctorId = dayOff.DoctorId,
                StartDate = dayOff.StartDate,
                EndDate = dayOff.EndDate,
                Reason = dayOff.Reason,
                CreatedAt = dayOff.CreatedAt,
                AffectedAppointments = affectedAppointments
            });
    }

    public async Task<ServiceResult<bool>> DeleteDayOffAsync(
        Guid callerUserId,
        Guid doctorId,
        Guid dayOffId,
        CancellationToken cancellationToken = default)
    {
        var dayOff = await _context.DoctorDaysOff
            .FirstOrDefaultAsync(d => d.Id == dayOffId && d.DoctorId == doctorId, cancellationToken);

        if (dayOff is null)
        {
            return ServiceResult<bool>.Failure(
                StatusCodes.Status404NotFound,
                "Day off not found.");
        }

        _context.DoctorDaysOff.Remove(dayOff);
        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            "DoctorDayOffDeleted",
            nameof(DoctorDayOff),
            dayOff.Id,
            new { doctorId, startDate = dayOff.StartDate.ToString("yyyy-MM-dd"), endDate = dayOff.EndDate.ToString("yyyy-MM-dd") }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(StatusCodes.Status200OK, true);
    }

    public async Task<bool> IsDoctorOnDayOffAsync(
        Guid doctorId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        return await _context.DoctorDaysOff
            .AsNoTracking()
            .AnyAsync(d =>
                d.DoctorId == doctorId &&
                d.StartDate <= date &&
                d.EndDate >= date,
                cancellationToken);
    }

    public async Task<ServiceResult<DoctorDailyAgendaDto>> GetDailyAgendaAsync(
        Guid doctorId,
        DateOnly? date,
        CancellationToken cancellationToken = default)
    {
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var doctorInfo = await GetDoctorAgendaHeaderAsync(doctorId, cancellationToken);
        if (doctorInfo is null)
        {
            return ServiceResult<DoctorDailyAgendaDto>.Failure(
                StatusCodes.Status404NotFound,
                "Doctor not found.");
        }

        var (schedules, daysOff, appointments) = await LoadAgendaRangeAsync(
            doctorId,
            targetDate,
            targetDate,
            cancellationToken);

        var dayAgenda = BuildDailyAgenda(
            doctorId,
            doctorInfo,
            targetDate,
            schedules,
            daysOff,
            appointments);

        return ServiceResult<DoctorDailyAgendaDto>.Success(StatusCodes.Status200OK, dayAgenda);
    }

    public async Task<ServiceResult<DoctorWeeklyAgendaDto>> GetWeeklyAgendaAsync(
        Guid doctorId,
        DateOnly? weekStartDate,
        CancellationToken cancellationToken = default)
    {
        var startDate = weekStartDate ?? GetStartOfWeekUtc(DateOnly.FromDateTime(DateTime.UtcNow));
        var endDate = startDate.AddDays(6);

        var doctorInfo = await GetDoctorAgendaHeaderAsync(doctorId, cancellationToken);
        if (doctorInfo is null)
        {
            return ServiceResult<DoctorWeeklyAgendaDto>.Failure(
                StatusCodes.Status404NotFound,
                "Doctor not found.");
        }

        var (schedules, daysOff, appointments) = await LoadAgendaRangeAsync(
            doctorId,
            startDate,
            endDate,
            cancellationToken);

        var days = Enumerable.Range(0, 7)
            .Select(offset => BuildDailyAgenda(
                doctorId,
                doctorInfo,
                startDate.AddDays(offset),
                schedules,
                daysOff,
                appointments))
            .ToList();

        var weekly = new DoctorWeeklyAgendaDto
        {
            DoctorId = doctorId,
            DoctorName = doctorInfo,
            WeekStartDate = startDate,
            WeekEndDate = endDate,
            Days = days
        };

        return ServiceResult<DoctorWeeklyAgendaDto>.Success(StatusCodes.Status200OK, weekly);
    }

    private async Task<bool> DoctorExistsAsync(Guid doctorId, CancellationToken cancellationToken) =>
        await _context.Doctors.AsNoTracking().AnyAsync(d => d.Id == doctorId, cancellationToken);

    private async Task<string?> GetDoctorAgendaHeaderAsync(Guid doctorId, CancellationToken cancellationToken) =>
        await _context.Doctors
            .AsNoTracking()
            .Where(d => d.Id == doctorId)
            .Select(d => d.User.FullName)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<(
        List<DoctorSchedule> Schedules,
        List<DoctorDayOff> DaysOff,
        List<AgendaAppointmentItemDto> Appointments)> LoadAgendaRangeAsync(
        Guid doctorId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken)
    {
        var schedules = await _context.DoctorSchedules
            .AsNoTracking()
            .Where(s => s.DoctorId == doctorId && s.IsActive)
            .OrderBy(s => s.StartTime)
            .ToListAsync(cancellationToken);

        var daysOff = await _context.DoctorDaysOff
            .AsNoTracking()
            .Where(d => d.DoctorId == doctorId && d.StartDate <= endDate && d.EndDate >= startDate)
            .ToListAsync(cancellationToken);

        var rangeStartUtc = startDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var rangeEndExclusiveUtc = endDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var appointments = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.DoctorId == doctorId &&
                a.Status != AppointmentStatus.Cancelled &&
                a.StartTime >= rangeStartUtc &&
                a.StartTime < rangeEndExclusiveUtc)
            .OrderBy(a => a.StartTime)
            .Select(a => new AgendaAppointmentItemDto
            {
                AppointmentId = a.Id,
                PatientId = a.PatientId,
                PatientName = a.Patient.FullName ?? (a.Patient.User != null ? a.Patient.User.FullName : string.Empty),
                StartTimeUtc = a.StartTime,
                EndTimeUtc = a.EndTime,
                Status = a.Status,
                VisitReason = a.VisitReason
            })
            .ToListAsync(cancellationToken);

        return (schedules, daysOff, appointments);
    }

    private static DoctorDailyAgendaDto BuildDailyAgenda(
        Guid doctorId,
        string doctorName,
        DateOnly date,
        List<DoctorSchedule> schedules,
        List<DoctorDayOff> daysOff,
        List<AgendaAppointmentItemDto> appointments)
    {
        var dayOff = daysOff.FirstOrDefault(d => d.StartDate <= date && d.EndDate >= date);
        var daySchedules = schedules
            .Where(s => s.DayOfWeek == date.DayOfWeek)
            .Select(MapToScheduleDto)
            .ToList();

        var dayAppointments = appointments
            .Where(a => DateOnly.FromDateTime(a.StartTimeUtc) == date)
            .ToList();

        return new DoctorDailyAgendaDto
        {
            DoctorId = doctorId,
            DoctorName = doctorName,
            Date = date,
            DayOfWeek = date.DayOfWeek,
            IsDayOff = dayOff is not null,
            DayOffReason = dayOff?.Reason,
            WorkingSchedules = daySchedules,
            Appointments = dayAppointments
        };
    }

    private async Task<bool> HasOverlappingScheduleAsync(
        Guid doctorId,
        UpsertDoctorScheduleRequestDto request,
        Guid? excludeScheduleId,
        CancellationToken cancellationToken)
    {
        return await _context.DoctorSchedules
            .AsNoTracking()
            .AnyAsync(s =>
                s.DoctorId == doctorId &&
                s.IsActive &&
                s.DayOfWeek == request.DayOfWeek &&
                (!excludeScheduleId.HasValue || s.Id != excludeScheduleId.Value) &&
                s.StartTime < request.EndTime &&
                request.StartTime < s.EndTime,
                cancellationToken);
    }

    private static string? ValidateScheduleInput(UpsertDoctorScheduleRequestDto request)
    {
        if (request.StartTime >= request.EndTime)
        {
            return "Start time must be before end time.";
        }

        if (request.AppointmentDuration is < 5 or > 240)
        {
            return "Appointment duration must be between 5 and 240 minutes.";
        }

        var windowMinutes = (request.EndTime - request.StartTime).TotalMinutes;
        if (windowMinutes < request.AppointmentDuration)
        {
            return "Working schedule window must be at least as long as the appointment duration.";
        }

        return null;
    }

    private static DateOnly GetStartOfWeekUtc(DateOnly today)
    {
        var diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
        return today.AddDays(-diff);
    }

    private static DoctorScheduleResponseDto MapToScheduleDto(DoctorSchedule schedule) =>
        new()
        {
            ScheduleId = schedule.Id,
            DoctorId = schedule.DoctorId,
            DayOfWeek = schedule.DayOfWeek,
            StartTime = schedule.StartTime,
            EndTime = schedule.EndTime,
            AppointmentDuration = schedule.AppointmentDuration,
            IsActive = schedule.IsActive
        };

    private static AuditLog CreateAuditLog(
        Guid userId,
        string action,
        string entityName,
        Guid entityId,
        object details) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            CreatedAt = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(details)
        };
}
