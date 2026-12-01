using System.Text.Json;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Appointments;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Options;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;

namespace ClinicAppointment.Api.Services;

public class AppointmentService : IAppointmentService
{
    private readonly ApplicationDbContext _context;
    private readonly ClinicSettings _clinicSettings;
    private readonly TimeProvider _timeProvider;

    public AppointmentService(
        ApplicationDbContext context,
        IOptions<ClinicSettings> clinicOptions,
        TimeProvider timeProvider)
    {
        _context = context;
        _clinicSettings = clinicOptions.Value;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult<AppointmentResponseDto>> BookAppointmentAsync(
        Guid callerUserId,
        UserRole callerRole,
        CreateAppointmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var targetPatientResult = await ResolveBookingPatientIdAsync(
            callerUserId,
            callerRole,
            request.PatientId,
            cancellationToken);

        if (!targetPatientResult.Succeeded)
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                targetPatientResult.StatusCode,
                targetPatientResult.ErrorMessage!);
        }

        var targetPatientId = targetPatientResult.Data;

        await using var transaction = await BeginTransactionIfSupportedAsync(cancellationToken);
        try
        {
            var buildResult = await ValidateAndBuildAppointmentAsync(
                targetPatientId,
                request.DoctorId,
                request.StartTimeUtc,
                request.VisitReason,
                rescheduledFromId: null,
                ignorePatientOverlapAppointmentId: null,
                cancellationToken);

            if (!buildResult.Succeeded)
            {
                return ServiceResult<AppointmentResponseDto>.Failure(
                    buildResult.StatusCode,
                    buildResult.ErrorMessage!);
            }

            var (appointment, patientName, doctorName, specialtyName) = buildResult.Data;

            _context.Appointments.Add(appointment);
            _context.Notifications.Add(CreateNotification(
                appointment.PatientId,
                appointment.Id,
                NotificationType.BookingConfirmation,
                $"Your appointment with {doctorName} on {appointment.StartTime:yyyy-MM-dd HH:mm} UTC is confirmed."));
            _context.AuditLogs.Add(CreateAuditLog(
                callerUserId,
                "AppointmentBooked",
                appointment.Id,
                new
                {
                    appointmentId = appointment.Id,
                    patientId = appointment.PatientId,
                    doctorId = appointment.DoctorId,
                    startTimeUtc = appointment.StartTime,
                    bookedByRole = callerRole.ToString()
                }));

            await _context.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return ServiceResult<AppointmentResponseDto>.Success(
                StatusCodes.Status201Created,
                MapToDto(appointment, patientName, doctorName, specialtyName));
        }
        catch (DbUpdateException)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status409Conflict,
                "This time slot was just booked by another user. Please choose another available slot.");
        }
    }

    public async Task<ServiceResult<IReadOnlyList<AppointmentResponseDto>>> GetAppointmentsAsync(
        Guid callerUserId,
        UserRole callerRole,
        AppointmentStatus? status = null,
        Guid? doctorId = null,
        Guid? patientId = null,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Appointments.AsNoTracking().AsQueryable();

        if (callerRole == UserRole.Patient)
        {
            query = query.Where(a =>
                a.Patient.UserId == callerUserId ||
                _context.Dependents.Any(d =>
                    d.DependentPatientId == a.PatientId &&
                    d.GuardianPatient.UserId == callerUserId));
        }
        else if (callerRole == UserRole.Doctor)
        {
            query = query.Where(a => a.Doctor.UserId == callerUserId);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        if (doctorId.HasValue)
        {
            query = query.Where(a => a.DoctorId == doctorId.Value);
        }

        if (patientId.HasValue)
        {
            query = query.Where(a => a.PatientId == patientId.Value);
        }

        if (fromUtc.HasValue)
        {
            var normalizedFrom = NormalizeUtc(fromUtc.Value);
            query = query.Where(a => a.StartTime >= normalizedFrom);
        }

        if (toUtc.HasValue)
        {
            var normalizedTo = NormalizeUtc(toUtc.Value);
            query = query.Where(a => a.StartTime <= normalizedTo);
        }

        var items = await query
            .OrderBy(a => a.StartTime)
            .Select(a => new AppointmentResponseDto
            {
                AppointmentId = a.Id,
                PatientId = a.PatientId,
                PatientName = a.Patient.FullName ?? (a.Patient.User != null ? a.Patient.User.FullName : string.Empty),
                DoctorId = a.DoctorId,
                DoctorName = a.Doctor.User.FullName,
                SpecialtyName = a.Doctor.Specialty.Name,
                StartTimeUtc = a.StartTime,
                EndTimeUtc = a.EndTime,
                Status = a.Status,
                VisitReason = a.VisitReason,
                CancellationReason = a.CancellationReason,
                RescheduledFromId = a.RescheduledFromId,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<AppointmentResponseDto>>.Success(
            StatusCodes.Status200OK,
            items);
    }

    public async Task<ServiceResult<AppointmentResponseDto>> GetAppointmentByIdAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        var dto = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.Id == appointmentId)
            .Select(a => new AppointmentResponseDto
            {
                AppointmentId = a.Id,
                PatientId = a.PatientId,
                PatientName = a.Patient.FullName ?? (a.Patient.User != null ? a.Patient.User.FullName : string.Empty),
                DoctorId = a.DoctorId,
                DoctorName = a.Doctor.User.FullName,
                SpecialtyName = a.Doctor.Specialty.Name,
                StartTimeUtc = a.StartTime,
                EndTimeUtc = a.EndTime,
                Status = a.Status,
                VisitReason = a.VisitReason,
                CancellationReason = a.CancellationReason,
                RescheduledFromId = a.RescheduledFromId,
                CreatedAt = a.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (dto is null)
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Appointment not found.");
        }

        return ServiceResult<AppointmentResponseDto>.Success(StatusCodes.Status200OK, dto);
    }

    public async Task<ServiceResult<AppointmentResponseDto>> CancelAppointmentAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid appointmentId,
        CancelAppointmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken);

        if (appointment is null)
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Appointment not found.");
        }

        if (!IsValidStatusTransition(appointment.Status, AppointmentStatus.Cancelled))
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                $"Cannot cancel an appointment with status '{appointment.Status}'.");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        // BR-06: Patients must cancel at least 2 hours before the appointment; Receptionist & Admin can cancel anytime.
        if (callerRole == UserRole.Patient &&
            appointment.StartTime - nowUtc < TimeSpan.FromHours(_clinicSettings.CancelRescheduleCutoffHours))
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                $"Patients cannot cancel an appointment less than {_clinicSettings.CancelRescheduleCutoffHours} hours before the scheduled start time. Please contact clinic reception.");
        }

        // BR-07: If a doctor cancels, a reason is required and the patient is notified immediately.
        var trimmedReason = string.IsNullOrWhiteSpace(request.CancellationReason)
            ? null
            : request.CancellationReason.Trim();

        if (callerRole == UserRole.Doctor && trimmedReason is null)
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "A cancellation reason is required when a doctor cancels an appointment.");
        }

        await using var transaction = await BeginTransactionIfSupportedAsync(cancellationToken);

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.CancellationReason = trimmedReason;

        var notificationMessage = trimmedReason is not null
            ? $"Your appointment with {appointment.Doctor.User.FullName} on {appointment.StartTime:yyyy-MM-dd HH:mm} UTC was cancelled. Reason: {trimmedReason}"
            : $"Your appointment with {appointment.Doctor.User.FullName} on {appointment.StartTime:yyyy-MM-dd HH:mm} UTC was cancelled.";

        _context.Notifications.Add(CreateNotification(
            appointment.PatientId,
            appointment.Id,
            NotificationType.Cancellation,
            notificationMessage));

        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            "AppointmentCancelled",
            appointment.Id,
            new { appointmentId = appointment.Id, cancelledByRole = callerRole.ToString(), reason = trimmedReason }));

        await _context.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return ServiceResult<AppointmentResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToDto(appointment));
    }

    public async Task<ServiceResult<AppointmentResponseDto>> RescheduleAppointmentAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid appointmentId,
        RescheduleAppointmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (callerRole == UserRole.Doctor)
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status403Forbidden,
                "Doctors cannot reschedule appointments directly; cancel with a reason or have reception reschedule.");
        }

        var oldAppointment = await _context.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken);

        if (oldAppointment is null)
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Appointment not found.");
        }

        if (oldAppointment.Status != AppointmentStatus.Confirmed)
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                $"Only Confirmed appointments can be rescheduled. Current status is '{oldAppointment.Status}'.");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        // BR-06: Two-hour cutoff applies to Patients; Receptionist & Admin may reschedule after the cutoff.
        if (callerRole == UserRole.Patient &&
            oldAppointment.StartTime - nowUtc < TimeSpan.FromHours(_clinicSettings.CancelRescheduleCutoffHours))
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                $"Patients cannot reschedule an appointment less than {_clinicSettings.CancelRescheduleCutoffHours} hours before the scheduled start time. Please contact clinic reception.");
        }

        await using var transaction = await BeginTransactionIfSupportedAsync(cancellationToken);
        try
        {
            var targetDoctorId = request.NewDoctorId ?? oldAppointment.DoctorId;
            var visitReason = string.IsNullOrWhiteSpace(request.VisitReason)
                ? oldAppointment.VisitReason
                : request.VisitReason.Trim();

            var buildResult = await ValidateAndBuildAppointmentAsync(
                oldAppointment.PatientId,
                targetDoctorId,
                request.NewStartTimeUtc,
                visitReason,
                rescheduledFromId: oldAppointment.Id,
                ignorePatientOverlapAppointmentId: oldAppointment.Id,
                cancellationToken);

            if (!buildResult.Succeeded)
            {
                return ServiceResult<AppointmentResponseDto>.Failure(
                    buildResult.StatusCode,
                    buildResult.ErrorMessage!);
            }

            var (newAppointment, patientName, doctorName, specialtyName) = buildResult.Data;

            oldAppointment.Status = AppointmentStatus.Cancelled;
            oldAppointment.CancellationReason = $"Rescheduled to appointment {newAppointment.Id}.";

            _context.Appointments.Add(newAppointment);
            _context.Notifications.Add(CreateNotification(
                newAppointment.PatientId,
                newAppointment.Id,
                NotificationType.Reschedule,
                $"Your appointment has been rescheduled to {doctorName} on {newAppointment.StartTime:yyyy-MM-dd HH:mm} UTC."));
            _context.AuditLogs.Add(CreateAuditLog(
                callerUserId,
                "AppointmentRescheduled",
                newAppointment.Id,
                new
                {
                    oldAppointmentId = oldAppointment.Id,
                    newAppointmentId = newAppointment.Id,
                    newStartTimeUtc = newAppointment.StartTime,
                    rescheduledByRole = callerRole.ToString()
                }));

            await _context.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return ServiceResult<AppointmentResponseDto>.Success(
                StatusCodes.Status200OK,
                MapToDto(newAppointment, patientName, doctorName, specialtyName));
        }
        catch (DbUpdateException)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status409Conflict,
                "The requested new slot was just booked by another user. Please choose another available slot.");
        }
    }

    public async Task<ServiceResult<AppointmentResponseDto>> CheckInAsync(
        Guid callerUserId,
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        return await TransitionStatusAsync(
            callerUserId,
            appointmentId,
            AppointmentStatus.CheckedIn,
            requireDoctorOwnership: false,
            auditAction: "AppointmentCheckedIn",
            cancellationToken);
    }

    public async Task<ServiceResult<AppointmentResponseDto>> CompleteAsync(
        Guid callerUserId,
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        return await TransitionStatusAsync(
            callerUserId,
            appointmentId,
            AppointmentStatus.Completed,
            requireDoctorOwnership: true,
            auditAction: "AppointmentCompleted",
            cancellationToken);
    }

    public async Task<ServiceResult<AppointmentResponseDto>> MarkNoShowAsync(
        Guid callerUserId,
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        return await TransitionStatusAsync(
            callerUserId,
            appointmentId,
            AppointmentStatus.NoShow,
            requireDoctorOwnership: true,
            auditAction: "AppointmentMarkedNoShow",
            cancellationToken);
    }

    public static bool IsValidStatusTransition(AppointmentStatus currentStatus, AppointmentStatus targetStatus)
    {
        return (currentStatus, targetStatus) switch
        {
            (AppointmentStatus.Confirmed, AppointmentStatus.CheckedIn) => true,
            (AppointmentStatus.Confirmed, AppointmentStatus.Cancelled) => true,
            (AppointmentStatus.Confirmed, AppointmentStatus.NoShow) => true,
            (AppointmentStatus.CheckedIn, AppointmentStatus.Completed) => true,
            _ => false
        };
    }

    private async Task<ServiceResult<AppointmentResponseDto>> TransitionStatusAsync(
        Guid callerUserId,
        Guid appointmentId,
        AppointmentStatus targetStatus,
        bool requireDoctorOwnership,
        string auditAction,
        CancellationToken cancellationToken)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken);

        if (appointment is null)
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Appointment not found.");
        }

        if (requireDoctorOwnership && appointment.Doctor.UserId != callerUserId)
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status403Forbidden,
                "Only the assigned doctor can update this appointment status.");
        }

        if (!IsValidStatusTransition(appointment.Status, targetStatus))
        {
            return ServiceResult<AppointmentResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                $"Invalid status transition from '{appointment.Status}' to '{targetStatus}'.");
        }

        appointment.Status = targetStatus;
        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            auditAction,
            appointment.Id,
            new { appointmentId = appointment.Id, newStatus = targetStatus.ToString() }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<AppointmentResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToDto(appointment));
    }

    private async Task<ServiceResult<Guid>> ResolveBookingPatientIdAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid? requestedPatientId,
        CancellationToken cancellationToken)
    {
        if (callerRole == UserRole.Patient)
        {
            if (requestedPatientId.HasValue)
            {
                return ServiceResult<Guid>.Success(StatusCodes.Status200OK, requestedPatientId.Value);
            }

            var ownPatientId = await _context.Patients
                .AsNoTracking()
                .Where(p => p.UserId == callerUserId)
                .Select(p => (Guid?)p.Id)
                .FirstOrDefaultAsync(cancellationToken);

            return ownPatientId.HasValue
                ? ServiceResult<Guid>.Success(StatusCodes.Status200OK, ownPatientId.Value)
                : ServiceResult<Guid>.Failure(StatusCodes.Status404NotFound, "Patient profile not found.");
        }

        if (!requestedPatientId.HasValue)
        {
            return ServiceResult<Guid>.Failure(
                StatusCodes.Status400BadRequest,
                "PatientId is required when booking on behalf of a patient.");
        }

        return ServiceResult<Guid>.Success(StatusCodes.Status200OK, requestedPatientId.Value);
    }

    private async Task<ServiceResult<(Appointment Appointment, string PatientName, string DoctorName, string SpecialtyName)>>
        ValidateAndBuildAppointmentAsync(
            Guid patientId,
            Guid doctorId,
            DateTime requestedStartTimeUtc,
            string? visitReason,
            Guid? rescheduledFromId,
            Guid? ignorePatientOverlapAppointmentId,
            CancellationToken cancellationToken)
    {
        var startTimeUtc = NormalizeUtc(requestedStartTimeUtc);
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        if (startTimeUtc <= nowUtc)
        {
            return ServiceResult<(Appointment, string, string, string)>.Failure(
                StatusCodes.Status400BadRequest,
                "Appointments cannot be booked in the past.");
        }

        var clinicTz = ResolveTimeZone(_clinicSettings.TimeZoneId);
        var localStart = TimeZoneInfo.ConvertTimeFromUtc(startTimeUtc, clinicTz);
        var slotDate = DateOnly.FromDateTime(localStart);
        var todayClinic = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, clinicTz));

        if (slotDate > todayClinic.AddDays(_clinicSettings.MaxBookingDaysAhead))
        {
            return ServiceResult<(Appointment, string, string, string)>.Failure(
                StatusCodes.Status400BadRequest,
                $"Appointments can only be booked up to {_clinicSettings.MaxBookingDaysAhead} days in advance.");
        }

        var patient = await _context.Patients
            .AsNoTracking()
            .Where(p => p.Id == patientId)
            .Select(p => new
            {
                p.Id,
                FullName = p.FullName ?? (p.User != null ? p.User.FullName : string.Empty)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (patient is null)
        {
            return ServiceResult<(Appointment, string, string, string)>.Failure(
                StatusCodes.Status404NotFound,
                "Patient not found.");
        }

        var doctor = await _context.Doctors
            .AsNoTracking()
            .Where(d => d.Id == doctorId)
            .Select(d => new
            {
                d.Id,
                FullName = d.User.FullName,
                IsActive = d.User.IsActive,
                SpecialtyName = d.Specialty.Name
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (doctor is null)
        {
            return ServiceResult<(Appointment, string, string, string)>.Failure(
                StatusCodes.Status404NotFound,
                "Doctor not found.");
        }

        if (!doctor.IsActive)
        {
            return ServiceResult<(Appointment, string, string, string)>.Failure(
                StatusCodes.Status400BadRequest,
                "Cannot book an appointment with an inactive doctor.");
        }

        // BR-03: Check doctor days off.
        var isOnDayOff = await _context.DoctorDaysOff
            .AsNoTracking()
            .AnyAsync(d => d.DoctorId == doctorId && d.StartDate <= slotDate && d.EndDate >= slotDate, cancellationToken);

        if (isOnDayOff)
        {
            return ServiceResult<(Appointment, string, string, string)>.Failure(
                StatusCodes.Status400BadRequest,
                "The doctor is on leave on the selected date.");
        }

        // BR-03: Verify slot aligns exactly with one of the doctor's active schedules for that DayOfWeek.
        var schedules = await _context.DoctorSchedules
            .AsNoTracking()
            .Where(s => s.DoctorId == doctorId && s.IsActive && s.DayOfWeek == slotDate.DayOfWeek)
            .ToListAsync(cancellationToken);

        var matchingSchedule = schedules.FirstOrDefault(s => IsExactSlotMatch(localStart.TimeOfDay, s));
        if (matchingSchedule is null)
        {
            return ServiceResult<(Appointment, string, string, string)>.Failure(
                StatusCodes.Status400BadRequest,
                "The requested time does not match an available slot in the doctor's working schedule.");
        }

        var endTimeUtc = startTimeUtc.AddMinutes(matchingSchedule.AppointmentDuration);

        // BR-01: Doctor cannot have overlapping active appointments.
        var doctorOverlap = await _context.Appointments
            .AsNoTracking()
            .AnyAsync(a =>
                a.DoctorId == doctorId &&
                a.Status != AppointmentStatus.Cancelled &&
                a.StartTime < endTimeUtc &&
                startTimeUtc < a.EndTime,
                cancellationToken);

        if (doctorOverlap)
        {
            return ServiceResult<(Appointment, string, string, string)>.Failure(
                StatusCodes.Status409Conflict,
                "This time slot is already booked for the selected doctor.");
        }

        // BR-02: Patient cannot have overlapping active appointments with any doctor.
        var patientOverlap = await _context.Appointments
            .AsNoTracking()
            .AnyAsync(a =>
                a.PatientId == patientId &&
                a.Status != AppointmentStatus.Cancelled &&
                (!ignorePatientOverlapAppointmentId.HasValue || a.Id != ignorePatientOverlapAppointmentId.Value) &&
                a.StartTime < endTimeUtc &&
                startTimeUtc < a.EndTime,
                cancellationToken);

        if (patientOverlap)
        {
            return ServiceResult<(Appointment, string, string, string)>.Failure(
                StatusCodes.Status409Conflict,
                "The patient already has another active appointment during this time.");
        }

        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            DoctorId = doctorId,
            StartTime = startTimeUtc,
            EndTime = endTimeUtc,
            Status = AppointmentStatus.Confirmed,
            VisitReason = string.IsNullOrWhiteSpace(visitReason) ? null : visitReason.Trim(),
            RescheduledFromId = rescheduledFromId,
            CreatedAt = nowUtc
        };

        return ServiceResult<(Appointment, string, string, string)>.Success(
            StatusCodes.Status200OK,
            (appointment, patient.FullName, doctor.FullName, doctor.SpecialtyName));
    }

    private async Task<IDbContextTransaction?> BeginTransactionIfSupportedAsync(CancellationToken cancellationToken)
    {
        return _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync(cancellationToken)
            : null;
    }

    private static bool IsExactSlotMatch(TimeSpan localTimeOfDay, DoctorSchedule schedule)
    {
        var scheduleStart = schedule.StartTime.ToTimeSpan();
        var scheduleEnd = schedule.EndTime.ToTimeSpan();
        var step = TimeSpan.FromMinutes(schedule.AppointmentDuration);

        if (localTimeOfDay < scheduleStart || localTimeOfDay + step > scheduleEnd)
        {
            return false;
        }

        var offsetTicks = (localTimeOfDay - scheduleStart).Ticks;
        return offsetTicks % step.Ticks == 0;
    }

    private static DateTime NormalizeUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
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

    private static AppointmentResponseDto MapToDto(Appointment appointment) =>
        MapToDto(
            appointment,
            appointment.Patient.FullName ?? appointment.Patient.User?.FullName ?? string.Empty,
            appointment.Doctor.User.FullName,
            appointment.Doctor.Specialty.Name);

    private static AppointmentResponseDto MapToDto(
        Appointment appointment,
        string patientName,
        string doctorName,
        string specialtyName) =>
        new()
        {
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            PatientName = patientName,
            DoctorId = appointment.DoctorId,
            DoctorName = doctorName,
            SpecialtyName = specialtyName,
            StartTimeUtc = appointment.StartTime,
            EndTimeUtc = appointment.EndTime,
            Status = appointment.Status,
            VisitReason = appointment.VisitReason,
            CancellationReason = appointment.CancellationReason,
            RescheduledFromId = appointment.RescheduledFromId,
            CreatedAt = appointment.CreatedAt
        };

    private static Notification CreateNotification(
        Guid patientId,
        Guid appointmentId,
        NotificationType type,
        string message) =>
        new()
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            AppointmentId = appointmentId,
            Type = type,
            Channel = NotificationChannel.Email,
            Message = message,
            Status = NotificationStatus.Pending,
            ScheduledAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

    private static AuditLog CreateAuditLog(
        Guid userId,
        string action,
        Guid entityId,
        object details) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Action = action,
            EntityName = nameof(Appointment),
            EntityId = entityId,
            CreatedAt = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(details)
        };
}
