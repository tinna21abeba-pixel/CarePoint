using ClinicAppointment.Api.DTOs.AuditLogs;

namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Queries and records audit logs for security-sensitive actions and record access.
/// </summary>
public interface IAuditLogService
{
    Task<ServiceResult<PagedResultDto<AuditLogItemDto>>> GetAuditLogsAsync(
        AuditLogFilterDto filter,
        CancellationToken cancellationToken = default);
}
