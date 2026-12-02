using System.Text.Json;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Staff;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Services;

public class StaffService : IStaffService
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public StaffService(ApplicationDbContext context, IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<ServiceResult<IReadOnlyList<StaffAccountResponseDto>>> GetStaffAccountsAsync(
        UserRole? roleFilter = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Users
            .AsNoTracking()
            .Where(u => u.Role != UserRole.Patient);

        if (roleFilter.HasValue)
        {
            query = query.Where(u => u.Role == roleFilter.Value);
        }

        var items = await query
            .OrderBy(u => u.Role)
            .ThenBy(u => u.FullName)
            .Select(u => MapToDto(u))
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<StaffAccountResponseDto>>.Success(
            StatusCodes.Status200OK,
            items);
    }

    public async Task<ServiceResult<StaffAccountResponseDto>> CreateStaffAccountAsync(
        Guid adminUserId,
        CreateStaffRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.Role is not (UserRole.Receptionist or UserRole.Admin))
        {
            return ServiceResult<StaffAccountResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Staff accounts created here must have role Receptionist or Admin. Use POST /api/doctors for Doctor accounts.");
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var emailExists = await _context.Users
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (emailExists)
        {
            return ServiceResult<StaffAccountResponseDto>.Failure(
                StatusCodes.Status409Conflict,
                "An account with this email already exists.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            Role = request.Role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _context.Users.Add(user);
        _context.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = adminUserId,
            Action = "StaffAccountCreated",
            EntityName = nameof(User),
            EntityId = user.Id,
            CreatedAt = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(new { email = user.Email, role = user.Role.ToString() })
        });

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<StaffAccountResponseDto>.Success(
            StatusCodes.Status201Created,
            MapToDto(user));
    }

    public async Task<ServiceResult<StaffAccountResponseDto>> SetUserActiveStatusAsync(
        Guid adminUserId,
        Guid targetUserId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        if (adminUserId == targetUserId && !isActive)
        {
            return ServiceResult<StaffAccountResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "You cannot deactivate your own admin account.");
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);

        if (user is null)
        {
            return ServiceResult<StaffAccountResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "User account not found.");
        }

        user.IsActive = isActive;
        _context.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = adminUserId,
            Action = isActive ? "UserAccountEnabled" : "UserAccountDisabled",
            EntityName = nameof(User),
            EntityId = user.Id,
            CreatedAt = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(new { targetUserId = user.Id, role = user.Role.ToString(), isActive })
        });

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<StaffAccountResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToDto(user));
    }

    private static StaffAccountResponseDto MapToDto(User user) =>
        new()
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAtUtc = user.CreatedAt
        };
}
