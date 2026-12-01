using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.AuditLogs;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Services;

public class AuditLogService : IAuditLogService
{
    private readonly ApplicationDbContext _context;

    public AuditLogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<PagedResultDto<AuditLogItemDto>>> GetAuditLogsAsync(
        AuditLogFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        if (filter.FromUtc.HasValue && filter.ToUtc.HasValue && filter.FromUtc > filter.ToUtc)
        {
            return ServiceResult<PagedResultDto<AuditLogItemDto>>.Failure(
                StatusCodes.Status400BadRequest,
                "FromUtc cannot be after ToUtc.");
        }

        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);

        var query = _context.AuditLogs
            .AsNoTracking()
            .AsQueryable();

        if (filter.UserId.HasValue)
        {
            query = query.Where(al => al.UserId == filter.UserId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Action))
        {
            var actionTerm = filter.Action.Trim().ToLowerInvariant();
            query = query.Where(al => al.Action.ToLower().Contains(actionTerm));
        }

        if (!string.IsNullOrWhiteSpace(filter.EntityName))
        {
            var entityTerm = filter.EntityName.Trim().ToLowerInvariant();
            query = query.Where(al => al.EntityName.ToLower() == entityTerm);
        }

        if (filter.EntityId.HasValue)
        {
            query = query.Where(al => al.EntityId == filter.EntityId.Value);
        }

        if (filter.FromUtc.HasValue)
        {
            var fromUtc = NormalizeUtc(filter.FromUtc.Value);
            query = query.Where(al => al.CreatedAt >= fromUtc);
        }

        if (filter.ToUtc.HasValue)
        {
            var toUtc = NormalizeUtc(filter.ToUtc.Value);
            query = query.Where(al => al.CreatedAt <= toUtc);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(al => al.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(al => new AuditLogItemDto
            {
                AuditLogId = al.Id,
                UserId = al.UserId,
                UserFullName = al.User != null ? al.User.FullName : null,
                UserEmail = al.User != null ? al.User.Email : null,
                UserRole = al.User != null ? al.User.Role.ToString() : null,
                Action = al.Action,
                EntityName = al.EntityName,
                EntityId = al.EntityId,
                CreatedAtUtc = al.CreatedAt,
                Details = al.Details
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<PagedResultDto<AuditLogItemDto>>.Success(
            StatusCodes.Status200OK,
            new PagedResultDto<AuditLogItemDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
    }

    private static DateTime NormalizeUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
}
