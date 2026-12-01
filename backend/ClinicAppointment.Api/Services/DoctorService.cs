using System.Text.Json;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Doctors;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Services;

public class DoctorService : IDoctorService
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public DoctorService(ApplicationDbContext context, IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<ServiceResult<IReadOnlyList<DoctorSummaryResponseDto>>> SearchDoctorsAsync(
        string? name,
        Guid? specialtyId,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Doctors
            .AsNoTracking()
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(d => d.User.IsActive);
        }

        if (specialtyId.HasValue)
        {
            query = query.Where(d => d.SpecialtyId == specialtyId.Value);
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            var searchTerm = name.Trim().ToLowerInvariant();
            query = query.Where(d => d.User.FullName.ToLower().Contains(searchTerm));
        }

        var doctors = await query
            .OrderBy(d => d.User.FullName)
            .Select(d => new DoctorSummaryResponseDto
            {
                DoctorId = d.Id,
                FullName = d.User.FullName,
                SpecialtyId = d.SpecialtyId,
                SpecialtyName = d.Specialty.Name,
                Bio = d.Bio,
                PhotoUrl = d.PhotoUrl,
                IsActive = d.User.IsActive
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<DoctorSummaryResponseDto>>.Success(
            StatusCodes.Status200OK,
            doctors);
    }

    public async Task<ServiceResult<DoctorDetailResponseDto>> GetDoctorByIdAsync(
        Guid doctorId,
        Guid? callerUserId,
        UserRole? callerRole,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _context.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .FirstOrDefaultAsync(d => d.Id == doctorId, cancellationToken);

        if (doctor is null)
        {
            return ServiceResult<DoctorDetailResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Doctor not found.");
        }

        var canViewPrivateContact = callerRole == UserRole.Admin ||
                                    (callerUserId.HasValue && doctor.UserId == callerUserId.Value);

        return ServiceResult<DoctorDetailResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToDetailDto(doctor, doctor.Specialty, canViewPrivateContact));
    }

    public async Task<ServiceResult<DoctorDetailResponseDto>> CreateDoctorAsync(
        Guid adminUserId,
        CreateDoctorRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var emailExists = await _context.Users
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (emailExists)
        {
            return ServiceResult<DoctorDetailResponseDto>.Failure(
                StatusCodes.Status409Conflict,
                "An account with this email already exists.");
        }

        var specialty = await _context.Specialties
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.SpecialtyId, cancellationToken);

        if (specialty is null)
        {
            return ServiceResult<DoctorDetailResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Specialty not found.");
        }

        if (!specialty.IsActive)
        {
            return ServiceResult<DoctorDetailResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Cannot assign an inactive specialty to a doctor.");
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            Role = UserRole.Doctor,
            IsActive = true,
            CreatedAt = now
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        var doctor = new Doctor
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SpecialtyId = specialty.Id,
            Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim(),
            PhotoUrl = string.IsNullOrWhiteSpace(request.PhotoUrl) ? null : request.PhotoUrl.Trim(),
            CreatedAt = now,
            User = user
        };

        _context.Users.Add(user);
        _context.Doctors.Add(doctor);
        _context.AuditLogs.Add(CreateAuditLog(
            adminUserId,
            "DoctorCreated",
            doctor.Id,
            new { doctorId = doctor.Id, email = user.Email, specialtyId = specialty.Id }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<DoctorDetailResponseDto>.Success(
            StatusCodes.Status201Created,
            MapToDetailDto(doctor, specialty, includeContact: true));
    }

    public async Task<ServiceResult<DoctorDetailResponseDto>> UpdateDoctorAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid doctorId,
        UpdateDoctorRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _context.Doctors
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .FirstOrDefaultAsync(d => d.Id == doctorId, cancellationToken);

        if (doctor is null)
        {
            return ServiceResult<DoctorDetailResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Doctor not found.");
        }

        if (callerRole == UserRole.Doctor)
        {
            if (doctor.UserId != callerUserId)
            {
                return ServiceResult<DoctorDetailResponseDto>.Failure(
                    StatusCodes.Status403Forbidden,
                    "Doctors can only update their own profile.");
            }

            if ((request.SpecialtyId.HasValue && request.SpecialtyId.Value != doctor.SpecialtyId) ||
                (request.IsActive.HasValue && request.IsActive.Value != doctor.User.IsActive))
            {
                return ServiceResult<DoctorDetailResponseDto>.Failure(
                    StatusCodes.Status403Forbidden,
                    "Only an Admin can change a doctor's specialty or active status.");
            }
        }
        else if (callerRole != UserRole.Admin)
        {
            return ServiceResult<DoctorDetailResponseDto>.Failure(
                StatusCodes.Status403Forbidden,
                "Access denied. You do not have permission to update doctor profiles.");
        }

        if (callerRole == UserRole.Admin)
        {
            if (request.SpecialtyId.HasValue && request.SpecialtyId.Value != doctor.SpecialtyId)
            {
                var newSpecialty = await _context.Specialties
                    .FirstOrDefaultAsync(s => s.Id == request.SpecialtyId.Value, cancellationToken);

                if (newSpecialty is null)
                {
                    return ServiceResult<DoctorDetailResponseDto>.Failure(
                        StatusCodes.Status404NotFound,
                        "Specialty not found.");
                }

                if (!newSpecialty.IsActive)
                {
                    return ServiceResult<DoctorDetailResponseDto>.Failure(
                        StatusCodes.Status400BadRequest,
                        "Cannot assign an inactive specialty to a doctor.");
                }

                doctor.SpecialtyId = newSpecialty.Id;
                doctor.Specialty = newSpecialty;
            }

            if (request.IsActive.HasValue)
            {
                doctor.User.IsActive = request.IsActive.Value;
            }
        }

        doctor.User.FullName = request.FullName.Trim();
        doctor.User.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        doctor.Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();
        doctor.PhotoUrl = string.IsNullOrWhiteSpace(request.PhotoUrl) ? null : request.PhotoUrl.Trim();

        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            "DoctorUpdated",
            doctor.Id,
            new { doctorId = doctor.Id, specialtyId = doctor.SpecialtyId, isActive = doctor.User.IsActive }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<DoctorDetailResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToDetailDto(doctor, doctor.Specialty, includeContact: true));
    }

    private static DoctorDetailResponseDto MapToDetailDto(
        Doctor doctor,
        Specialty specialty,
        bool includeContact) =>
        new()
        {
            DoctorId = doctor.Id,
            UserId = doctor.UserId,
            FullName = doctor.User.FullName,
            Email = includeContact ? doctor.User.Email : null,
            PhoneNumber = includeContact ? doctor.User.PhoneNumber : null,
            SpecialtyId = doctor.SpecialtyId,
            SpecialtyName = specialty.Name,
            SpecialtyDescription = specialty.Description,
            Bio = doctor.Bio,
            PhotoUrl = doctor.PhotoUrl,
            IsActive = doctor.User.IsActive,
            CreatedAt = doctor.CreatedAt
        };

    private static AuditLog CreateAuditLog(Guid userId, string action, Guid entityId, object details) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Action = action,
            EntityName = nameof(Doctor),
            EntityId = entityId,
            CreatedAt = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(details)
        };
}
