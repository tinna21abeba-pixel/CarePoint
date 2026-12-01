using ClinicAppointment.Api.DTOs.Reports;

namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Generates administrative clinic reports (appointments/day, busiest doctors, rates, new patients).
/// </summary>
public interface IReportService
{
    Task<ServiceResult<ClinicReportSummaryDto>> GetSummaryReportAsync(
        Guid adminUserId,
        DateOnly? fromDate,
        DateOnly? toDate,
        Guid? doctorId,
        CancellationToken cancellationToken = default);
}
