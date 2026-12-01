using System.Text.Json;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Reports;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public ReportService(ApplicationDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult<ClinicReportSummaryDto>> GetSummaryReportAsync(
        Guid adminUserId,
        DateOnly? fromDate,
        DateOnly? toDate,
        Guid? doctorId,
        CancellationToken cancellationToken = default)
    {
        var todayUtc = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var effectiveTo = toDate ?? todayUtc;
        var effectiveFrom = fromDate ?? effectiveTo.AddDays(-29);

        if (effectiveFrom > effectiveTo)
        {
            return ServiceResult<ClinicReportSummaryDto>.Failure(
                StatusCodes.Status400BadRequest,
                "FromDate cannot be after ToDate.");
        }

        if (doctorId.HasValue)
        {
            var doctorExists = await _context.Doctors
                .AsNoTracking()
                .AnyAsync(d => d.Id == doctorId.Value, cancellationToken);

            if (!doctorExists)
            {
                return ServiceResult<ClinicReportSummaryDto>.Failure(
                    StatusCodes.Status404NotFound,
                    "Doctor not found.");
            }
        }

        var rangeStartUtc = effectiveFrom.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var rangeEndExclusiveUtc = effectiveTo.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var appointmentQuery = _context.Appointments
            .AsNoTracking()
            .Where(a => a.StartTime >= rangeStartUtc && a.StartTime < rangeEndExclusiveUtc);

        if (doctorId.HasValue)
        {
            appointmentQuery = appointmentQuery.Where(a => a.DoctorId == doctorId.Value);
        }

        var appointments = await appointmentQuery
            .Select(a => new
            {
                a.StartTime,
                a.Status,
                a.DoctorId,
                DoctorName = a.Doctor.User.FullName,
                SpecialtyName = a.Doctor.Specialty.Name
            })
            .ToListAsync(cancellationToken);

        var newPatientDates = await _context.Patients
            .AsNoTracking()
            .Where(p => p.CreatedAt >= rangeStartUtc && p.CreatedAt < rangeEndExclusiveUtc)
            .Select(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

        var totalAppointments = appointments.Count;
        var completedCount = appointments.Count(a => a.Status == AppointmentStatus.Completed);
        var cancelledCount = appointments.Count(a => a.Status == AppointmentStatus.Cancelled);
        var noShowCount = appointments.Count(a => a.Status == AppointmentStatus.NoShow);

        var cancellationRate = totalAppointments == 0
            ? 0m
            : Math.Round((decimal)cancelledCount * 100m / totalAppointments, 2);

        var noShowRate = totalAppointments == 0
            ? 0m
            : Math.Round((decimal)noShowCount * 100m / totalAppointments, 2);

        var appointmentsPerDay = appointments
            .GroupBy(a => DateOnly.FromDateTime(a.StartTime))
            .OrderBy(g => g.Key)
            .Select(g => new AppointmentsPerDayItemDto
            {
                Date = g.Key,
                TotalAppointments = g.Count(),
                ConfirmedCount = g.Count(x => x.Status == AppointmentStatus.Confirmed),
                CheckedInCount = g.Count(x => x.Status == AppointmentStatus.CheckedIn),
                CompletedCount = g.Count(x => x.Status == AppointmentStatus.Completed),
                CancelledCount = g.Count(x => x.Status == AppointmentStatus.Cancelled),
                NoShowCount = g.Count(x => x.Status == AppointmentStatus.NoShow)
            })
            .ToList();

        var busiestDoctors = appointments
            .GroupBy(a => new { a.DoctorId, a.DoctorName, a.SpecialtyName })
            .Select(g => new BusiestDoctorItemDto
            {
                DoctorId = g.Key.DoctorId,
                DoctorName = g.Key.DoctorName,
                SpecialtyName = g.Key.SpecialtyName,
                TotalAppointments = g.Count(),
                ActiveOrCompletedAppointments = g.Count(x => x.Status != AppointmentStatus.Cancelled),
                CompletedAppointments = g.Count(x => x.Status == AppointmentStatus.Completed),
                CancelledAppointments = g.Count(x => x.Status == AppointmentStatus.Cancelled),
                NoShowAppointments = g.Count(x => x.Status == AppointmentStatus.NoShow)
            })
            .OrderByDescending(d => d.ActiveOrCompletedAppointments)
            .ThenByDescending(d => d.TotalAppointments)
            .ThenBy(d => d.DoctorName)
            .ToList();

        var newPatientsPerDay = newPatientDates
            .GroupBy(dt => DateOnly.FromDateTime(dt))
            .OrderBy(g => g.Key)
            .Select(g => new NewPatientsPerDayItemDto
            {
                Date = g.Key,
                Count = g.Count()
            })
            .ToList();

        _context.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = adminUserId,
            Action = "ReportViewed",
            EntityName = "ClinicReport",
            EntityId = doctorId,
            CreatedAt = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(new
            {
                fromDate = effectiveFrom.ToString("yyyy-MM-dd"),
                toDate = effectiveTo.ToString("yyyy-MM-dd"),
                doctorId
            })
        });
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<ClinicReportSummaryDto>.Success(
            StatusCodes.Status200OK,
            new ClinicReportSummaryDto
            {
                FromDate = effectiveFrom,
                ToDate = effectiveTo,
                DoctorId = doctorId,
                TotalAppointments = totalAppointments,
                CompletedAppointments = completedCount,
                CancelledAppointments = cancelledCount,
                NoShowAppointments = noShowCount,
                CancellationRatePercent = cancellationRate,
                NoShowRatePercent = noShowRate,
                NewPatientsCount = newPatientDates.Count,
                AppointmentsPerDay = appointmentsPerDay,
                BusiestDoctors = busiestDoctors,
                NewPatientsPerDay = newPatientsPerDay
            });
    }
}
