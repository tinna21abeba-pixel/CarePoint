using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Availability;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Options;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClinicAppointment.Api.Services;

public class AvailabilityService : IAvailabilityService
{
    private readonly ApplicationDbContext _context;
    private readonly ClinicSettings _clinicSettings;
    private readonly TimeProvider _timeProvider;

    public AvailabilityService(
        ApplicationDbContext context,
        IOptions<ClinicSettings> clinicOptions,
        TimeProvider timeProvider)
    {
        _context = context;
        _clinicSettings = clinicOptions.Value;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult<AvailableSlotsResponseDto>> GetAvailableSlotsAsync(
        Guid doctorId,
        DateOnly date,
        Guid? patientId = null,
        Guid? callerUserId = null,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _context.Doctors
            .AsNoTracking()
            .Where(d => d.Id == doctorId)
            .Select(d => new
            {
                d.Id,
                FullName = d.User.FullName,
                IsActive = d.User.IsActive
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (doctor is null)
        {
            return ServiceResult<AvailableSlotsResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Doctor not found.");
        }

        var clinicTimeZone = ResolveTimeZone(_clinicSettings.TimeZoneId);
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var todayClinic = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, clinicTimeZone));
        var maxBookingDate = todayClinic.AddDays(_clinicSettings.MaxBookingDaysAhead);

        // BR-04: Cannot book or search slots in the past.
        if (date < todayClinic)
        {
            return ServiceResult<AvailableSlotsResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Cannot view or book appointment slots for past dates.");
        }

        // BR-05: Patients can book up to 60 days ahead.
        if (date > maxBookingDate)
        {
            return ServiceResult<AvailableSlotsResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                $"Appointments can only be booked up to {_clinicSettings.MaxBookingDaysAhead} days in advance.");
        }

        if (!doctor.IsActive)
        {
            return ServiceResult<AvailableSlotsResponseDto>.Success(
                StatusCodes.Status200OK,
                BuildEmptyResponse(doctor.Id, doctor.FullName, date, isDayOff: false, "Doctor is currently inactive."));
        }

        // BR-03: Check doctor days off.
        var dayOff = await _context.DoctorDaysOff
            .AsNoTracking()
            .Where(d => d.DoctorId == doctorId && d.StartDate <= date && d.EndDate >= date)
            .Select(d => new { d.Reason })
            .FirstOrDefaultAsync(cancellationToken);

        if (dayOff is not null)
        {
            return ServiceResult<AvailableSlotsResponseDto>.Success(
                StatusCodes.Status200OK,
                BuildEmptyResponse(
                    doctor.Id,
                    doctor.FullName,
                    date,
                    isDayOff: true,
                    string.IsNullOrWhiteSpace(dayOff.Reason) ? "Doctor is on leave." : dayOff.Reason));
        }

        var schedules = await _context.DoctorSchedules
            .AsNoTracking()
            .Where(s => s.DoctorId == doctorId && s.IsActive && s.DayOfWeek == date.DayOfWeek)
            .OrderBy(s => s.StartTime)
            .ToListAsync(cancellationToken);

        if (schedules.Count == 0)
        {
            return ServiceResult<AvailableSlotsResponseDto>.Success(
                StatusCodes.Status200OK,
                BuildEmptyResponse(doctor.Id, doctor.FullName, date, isDayOff: false, "Doctor has no working hours on this day."));
        }

        // Determine effective patient ID for cross-doctor overlap filtering (BR-02).
        var effectivePatientId = patientId;
        if (!effectivePatientId.HasValue && callerUserId.HasValue)
        {
            effectivePatientId = await _context.Patients
                .AsNoTracking()
                .Where(p => p.UserId == callerUserId.Value)
                .Select(p => (Guid?)p.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var dayStartUtc = ConvertClinicLocalToUtc(date, TimeSpan.Zero, clinicTimeZone);
        var dayEndUtc = ConvertClinicLocalToUtc(date.AddDays(1), TimeSpan.Zero, clinicTimeZone);

        // BR-01: Doctor's active (non-cancelled) appointments overlapping this date.
        var doctorAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.DoctorId == doctorId &&
                a.Status != AppointmentStatus.Cancelled &&
                a.StartTime < dayEndUtc &&
                a.EndTime > dayStartUtc)
            .Select(a => new AppointmentInterval(a.StartTime, a.EndTime))
            .ToListAsync(cancellationToken);

        // BR-02: Patient's active appointments across ALL doctors overlapping this date.
        var patientAppointments = effectivePatientId.HasValue
            ? await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.PatientId == effectivePatientId.Value &&
                    a.Status != AppointmentStatus.Cancelled &&
                    a.StartTime < dayEndUtc &&
                    a.EndTime > dayStartUtc)
                .Select(a => new AppointmentInterval(a.StartTime, a.EndTime))
                .ToListAsync(cancellationToken)
            : new List<AppointmentInterval>();

        var availableSlots = new List<AvailableSlotDto>();

        foreach (var schedule in schedules)
        {
            var cursor = schedule.StartTime.ToTimeSpan();
            var scheduleEnd = schedule.EndTime.ToTimeSpan();
            var step = TimeSpan.FromMinutes(schedule.AppointmentDuration);

            while (cursor + step <= scheduleEnd)
            {
                var slotStartUtc = ConvertClinicLocalToUtc(date, cursor, clinicTimeZone);
                var slotEndUtc = ConvertClinicLocalToUtc(date, cursor + step, clinicTimeZone);
                cursor += step;

                // BR-04: Exclude slots that have already started or passed.
                if (slotStartUtc <= nowUtc)
                {
                    continue;
                }

                // BR-01: Exclude slots overlapping an active appointment for this doctor.
                if (OverlapsAny(slotStartUtc, slotEndUtc, doctorAppointments))
                {
                    continue;
                }

                // BR-02: Exclude slots overlapping an active appointment for this patient with any doctor.
                if (OverlapsAny(slotStartUtc, slotEndUtc, patientAppointments))
                {
                    continue;
                }

                availableSlots.Add(new AvailableSlotDto
                {
                    StartTimeUtc = slotStartUtc,
                    EndTimeUtc = slotEndUtc,
                    DurationMinutes = schedule.AppointmentDuration
                });
            }
        }

        return ServiceResult<AvailableSlotsResponseDto>.Success(
            StatusCodes.Status200OK,
            new AvailableSlotsResponseDto
            {
                DoctorId = doctor.Id,
                DoctorName = doctor.FullName,
                Date = date,
                DayOfWeek = date.DayOfWeek,
                IsDayOff = false,
                Slots = availableSlots
            });
    }

    private static bool OverlapsAny(
        DateTime slotStartUtc,
        DateTime slotEndUtc,
        List<AppointmentInterval> existingAppointments)
    {
        return existingAppointments.Any(existing =>
            slotStartUtc < existing.EndTimeUtc &&
            existing.StartTimeUtc < slotEndUtc);
    }

    private static DateTime ConvertClinicLocalToUtc(
        DateOnly date,
        TimeSpan timeOfDay,
        TimeZoneInfo clinicTimeZone)
    {
        var baseLocal = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified).Add(timeOfDay);
        return TimeZoneInfo.ConvertTimeToUtc(baseLocal, clinicTimeZone);
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId) ||
            string.Equals(timeZoneId, "UTC", StringComparison.OrdinalIgnoreCase))
        {
            return TimeZoneInfo.Utc;
        }

        return TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var tz)
            ? tz
            : TimeZoneInfo.Utc;
    }

    private static AvailableSlotsResponseDto BuildEmptyResponse(
        Guid doctorId,
        string doctorName,
        DateOnly date,
        bool isDayOff,
        string reason) =>
        new()
        {
            DoctorId = doctorId,
            DoctorName = doctorName,
            Date = date,
            DayOfWeek = date.DayOfWeek,
            IsDayOff = isDayOff,
            UnavailableReason = reason,
            Slots = Array.Empty<AvailableSlotDto>()
        };

    private sealed record AppointmentInterval(DateTime StartTimeUtc, DateTime EndTimeUtc);
}
