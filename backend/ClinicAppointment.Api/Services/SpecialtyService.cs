using System.Text.Json;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Specialties;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Services;

public class SpecialtyService : ISpecialtyService
{
    private readonly ApplicationDbContext _context;

    public SpecialtyService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<IReadOnlyList<SpecialtyResponseDto>>> GetSpecialtiesAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Specialties.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(s => s.IsActive);
        }

        var specialties = await query
            .OrderBy(s => s.Name)
            .Select(s => new SpecialtyResponseDto
            {
                SpecialtyId = s.Id,
                Name = s.Name,
                Description = s.Description,
                IsActive = s.IsActive,
                DoctorCount = s.Doctors.Count
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<SpecialtyResponseDto>>.Success(
            StatusCodes.Status200OK,
            specialties);
    }

    public async Task<ServiceResult<SpecialtyResponseDto>> GetSpecialtyByIdAsync(
        Guid specialtyId,
        CancellationToken cancellationToken = default)
    {
        var specialty = await _context.Specialties
            .AsNoTracking()
            .Where(s => s.Id == specialtyId)
            .Select(s => new SpecialtyResponseDto
            {
                SpecialtyId = s.Id,
                Name = s.Name,
                Description = s.Description,
                IsActive = s.IsActive,
                DoctorCount = s.Doctors.Count
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (specialty is null)
        {
            return ServiceResult<SpecialtyResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Specialty not found.");
        }

        return ServiceResult<SpecialtyResponseDto>.Success(StatusCodes.Status200OK, specialty);
    }

    public async Task<ServiceResult<SpecialtyResponseDto>> CreateSpecialtyAsync(
        Guid adminUserId,
        CreateSpecialtyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var trimmedName = request.Name.Trim();
        var normalizedName = trimmedName.ToLowerInvariant();

        var exists = await _context.Specialties
            .AnyAsync(s => s.Name.ToLower() == normalizedName, cancellationToken);

        if (exists)
        {
            return ServiceResult<SpecialtyResponseDto>.Failure(
                StatusCodes.Status409Conflict,
                "A specialty with this name already exists.");
        }

        var specialty = new Specialty
        {
            Id = Guid.NewGuid(),
            Name = trimmedName,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsActive = true
        };

        _context.Specialties.Add(specialty);
        _context.AuditLogs.Add(CreateAuditLog(
            adminUserId,
            "SpecialtyCreated",
            specialty.Id,
            new { name = specialty.Name }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<SpecialtyResponseDto>.Success(
            StatusCodes.Status201Created,
            MapToDto(specialty, doctorCount: 0));
    }

    public async Task<ServiceResult<SpecialtyResponseDto>> UpdateSpecialtyAsync(
        Guid adminUserId,
        Guid specialtyId,
        UpdateSpecialtyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var specialty = await _context.Specialties
            .Include(s => s.Doctors)
            .FirstOrDefaultAsync(s => s.Id == specialtyId, cancellationToken);

        if (specialty is null)
        {
            return ServiceResult<SpecialtyResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Specialty not found.");
        }

        var trimmedName = request.Name.Trim();
        var normalizedName = trimmedName.ToLowerInvariant();

        var duplicateExists = await _context.Specialties
            .AnyAsync(s => s.Id != specialtyId && s.Name.ToLower() == normalizedName, cancellationToken);

        if (duplicateExists)
        {
            return ServiceResult<SpecialtyResponseDto>.Failure(
                StatusCodes.Status409Conflict,
                "Another specialty with this name already exists.");
        }

        specialty.Name = trimmedName;
        specialty.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        if (request.IsActive.HasValue)
        {
            specialty.IsActive = request.IsActive.Value;
        }

        _context.AuditLogs.Add(CreateAuditLog(
            adminUserId,
            "SpecialtyUpdated",
            specialty.Id,
            new { name = specialty.Name, isActive = specialty.IsActive }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<SpecialtyResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToDto(specialty, specialty.Doctors.Count));
    }

    public async Task<ServiceResult<SpecialtyResponseDto>> DeactivateSpecialtyAsync(
        Guid adminUserId,
        Guid specialtyId,
        CancellationToken cancellationToken = default)
    {
        var specialty = await _context.Specialties
            .Include(s => s.Doctors)
            .FirstOrDefaultAsync(s => s.Id == specialtyId, cancellationToken);

        if (specialty is null)
        {
            return ServiceResult<SpecialtyResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Specialty not found.");
        }

        specialty.IsActive = false;
        _context.AuditLogs.Add(CreateAuditLog(
            adminUserId,
            "SpecialtyDeactivated",
            specialty.Id,
            new { name = specialty.Name, doctorCount = specialty.Doctors.Count }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<SpecialtyResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToDto(specialty, specialty.Doctors.Count));
    }

    public async Task<ServiceResult<string>> DeleteOrDeactivateSpecialtyAsync(
        Guid adminUserId,
        Guid specialtyId,
        CancellationToken cancellationToken = default)
    {
        var specialty = await _context.Specialties
            .Include(s => s.Doctors)
            .FirstOrDefaultAsync(s => s.Id == specialtyId, cancellationToken);

        if (specialty is null)
        {
            return ServiceResult<string>.Failure(
                StatusCodes.Status404NotFound,
                "Specialty not found.");
        }

        // Preserve referential integrity: if doctors already use this specialty, deactivate instead of deleting.
        if (specialty.Doctors.Count > 0)
        {
            specialty.IsActive = false;
            _context.AuditLogs.Add(CreateAuditLog(
                adminUserId,
                "SpecialtyDeactivated",
                specialty.Id,
                new { name = specialty.Name, reason = "InUseByDoctors", doctorCount = specialty.Doctors.Count }));

            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<string>.Success(
                StatusCodes.Status200OK,
                "Specialty is currently assigned to doctors and has been deactivated instead of deleted.");
        }

        _context.Specialties.Remove(specialty);
        _context.AuditLogs.Add(CreateAuditLog(
            adminUserId,
            "SpecialtyDeleted",
            specialty.Id,
            new { name = specialty.Name }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<string>.Success(
            StatusCodes.Status200OK,
            "Specialty deleted successfully.");
    }

    private static SpecialtyResponseDto MapToDto(Specialty specialty, int doctorCount) =>
        new()
        {
            SpecialtyId = specialty.Id,
            Name = specialty.Name,
            Description = specialty.Description,
            IsActive = specialty.IsActive,
            DoctorCount = doctorCount
        };

    private static AuditLog CreateAuditLog(Guid userId, string action, Guid entityId, object details) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Action = action,
            EntityName = nameof(Specialty),
            EntityId = entityId,
            CreatedAt = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(details)
        };
}
