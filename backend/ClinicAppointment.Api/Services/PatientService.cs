using System.Text.Json;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Patients;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Services;

public class PatientService : IPatientService
{
    private readonly ApplicationDbContext _context;

    public PatientService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<PatientProfileResponseDto>> GetOwnProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var patient = await _context.Patients
            .AsNoTracking()
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (patient is null)
        {
            return ServiceResult<PatientProfileResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Patient profile not found.");
        }

        return ServiceResult<PatientProfileResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToProfileDto(patient));
    }

    public async Task<ServiceResult<PatientProfileResponseDto>> UpdateOwnProfileAsync(
        Guid userId,
        UpdatePatientProfileRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidPastDate(request.DateOfBirth))
        {
            return ServiceResult<PatientProfileResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Date of birth must be a valid past date.");
        }

        var patient = await _context.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (patient is null || patient.User is null)
        {
            return ServiceResult<PatientProfileResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Patient profile not found.");
        }

        var trimmedName = request.FullName.Trim();
        var trimmedPhone = request.PhoneNumber.Trim();

        patient.FullName = trimmedName;
        patient.PhoneNumber = trimmedPhone;
        patient.DateOfBirth = request.DateOfBirth;
        patient.Gender = request.Gender;

        patient.User.FullName = trimmedName;
        patient.User.PhoneNumber = trimmedPhone;

        _context.AuditLogs.Add(CreateAuditLog(
            userId,
            "PatientProfileUpdated",
            nameof(Patient),
            patient.Id,
            new { patientId = patient.Id }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<PatientProfileResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToProfileDto(patient));
    }

    public async Task<ServiceResult<PatientProfileResponseDto>> GetPatientByIdAsync(
        Guid patientId,
        Guid? callerUserId = null,
        CancellationToken cancellationToken = default)
    {
        var patient = await _context.Patients
            .AsNoTracking()
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken);

        if (patient is null)
        {
            return ServiceResult<PatientProfileResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Patient not found.");
        }

        if (callerUserId.HasValue)
        {
            _context.AuditLogs.Add(CreateAuditLog(
                callerUserId.Value,
                "PatientRecordViewed",
                nameof(Patient),
                patient.Id,
                new { patientId = patient.Id }));
            await _context.SaveChangesAsync(cancellationToken);
        }

        return ServiceResult<PatientProfileResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToProfileDto(patient));
    }

    public async Task<ServiceResult<PatientProfileResponseDto>> RegisterWalkInPatientAsync(
        Guid receptionistUserId,
        RegisterWalkInPatientRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.DateOfBirth.HasValue && !IsValidPastDate(request.DateOfBirth.Value))
        {
            return ServiceResult<PatientProfileResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Date of birth must be a valid past date.");
        }

        var now = DateTime.UtcNow;
        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            UserId = null,
            FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            CreatedAt = now
        };

        _context.Patients.Add(patient);
        _context.AuditLogs.Add(CreateAuditLog(
            receptionistUserId,
            "WalkInPatientRegistered",
            nameof(Patient),
            patient.Id,
            new { patientId = patient.Id, fullName = patient.FullName }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<PatientProfileResponseDto>.Success(
            StatusCodes.Status201Created,
            MapToProfileDto(patient));
    }

    public async Task<ServiceResult<IReadOnlyList<DependentResponseDto>>> GetDependentsAsync(
        Guid guardianUserId,
        CancellationToken cancellationToken = default)
    {
        var guardian = await _context.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == guardianUserId, cancellationToken);

        if (guardian is null)
        {
            return ServiceResult<IReadOnlyList<DependentResponseDto>>.Failure(
                StatusCodes.Status404NotFound,
                "Guardian patient profile not found.");
        }

        var dependents = await _context.Dependents
            .AsNoTracking()
            .Where(d => d.GuardianPatientId == guardian.Id)
            .OrderBy(d => d.CreatedAt)
            .Select(d => new DependentResponseDto
            {
                DependentId = d.Id,
                DependentPatientId = d.DependentPatientId,
                FullName = d.DependentPatient.FullName ?? (d.DependentPatient.User != null ? d.DependentPatient.User.FullName : string.Empty),
                PhoneNumber = d.DependentPatient.PhoneNumber ?? (d.DependentPatient.User != null ? d.DependentPatient.User.PhoneNumber : null),
                DateOfBirth = d.DependentPatient.DateOfBirth,
                Gender = d.DependentPatient.Gender,
                Relationship = d.Relationship,
                CreatedAt = d.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<DependentResponseDto>>.Success(
            StatusCodes.Status200OK,
            dependents);
    }

    public async Task<ServiceResult<DependentResponseDto>> AddDependentAsync(
        Guid guardianUserId,
        CreateDependentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.DateOfBirth.HasValue && !IsValidPastDate(request.DateOfBirth.Value))
        {
            return ServiceResult<DependentResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Date of birth must be a valid past date.");
        }

        var guardian = await _context.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == guardianUserId, cancellationToken);

        if (guardian is null)
        {
            return ServiceResult<DependentResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Guardian patient profile not found.");
        }

        var now = DateTime.UtcNow;
        var dependentPatient = new Patient
        {
            Id = Guid.NewGuid(),
            UserId = null,
            FullName = request.FullName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
                ? guardian.PhoneNumber ?? guardian.User?.PhoneNumber
                : request.PhoneNumber.Trim(),
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            CreatedAt = now
        };

        var dependentLink = new Dependent
        {
            Id = Guid.NewGuid(),
            GuardianPatientId = guardian.Id,
            DependentPatientId = dependentPatient.Id,
            Relationship = request.Relationship.Trim(),
            CreatedAt = now
        };

        _context.Patients.Add(dependentPatient);
        _context.Dependents.Add(dependentLink);
        _context.AuditLogs.Add(CreateAuditLog(
            guardianUserId,
            "DependentAdded",
            nameof(Dependent),
            dependentLink.Id,
            new { dependentPatientId = dependentPatient.Id, relationship = dependentLink.Relationship }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<DependentResponseDto>.Success(
            StatusCodes.Status201Created,
            MapToDependentDto(dependentLink, dependentPatient));
    }

    public async Task<ServiceResult<DependentResponseDto>> UpdateDependentAsync(
        Guid guardianUserId,
        Guid dependentId,
        UpdateDependentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.DateOfBirth.HasValue && !IsValidPastDate(request.DateOfBirth.Value))
        {
            return ServiceResult<DependentResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Date of birth must be a valid past date.");
        }

        var dependentLink = await _context.Dependents
            .Include(d => d.DependentPatient)
            .FirstOrDefaultAsync(
                d => d.Id == dependentId && d.GuardianPatient.UserId == guardianUserId,
                cancellationToken);

        if (dependentLink is null)
        {
            return ServiceResult<DependentResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Dependent not found.");
        }

        dependentLink.Relationship = request.Relationship.Trim();
        dependentLink.DependentPatient.FullName = request.FullName.Trim();
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            dependentLink.DependentPatient.PhoneNumber = request.PhoneNumber.Trim();
        }

        dependentLink.DependentPatient.DateOfBirth = request.DateOfBirth;
        dependentLink.DependentPatient.Gender = request.Gender;

        _context.AuditLogs.Add(CreateAuditLog(
            guardianUserId,
            "DependentUpdated",
            nameof(Dependent),
            dependentLink.Id,
            new { dependentPatientId = dependentLink.DependentPatientId }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<DependentResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToDependentDto(dependentLink, dependentLink.DependentPatient));
    }

    public async Task<ServiceResult<bool>> RemoveDependentAsync(
        Guid guardianUserId,
        Guid dependentId,
        CancellationToken cancellationToken = default)
    {
        var dependentLink = await _context.Dependents
            .FirstOrDefaultAsync(
                d => d.Id == dependentId && d.GuardianPatient.UserId == guardianUserId,
                cancellationToken);

        if (dependentLink is null)
        {
            return ServiceResult<bool>.Failure(
                StatusCodes.Status404NotFound,
                "Dependent not found.");
        }

        var hasActiveAppointments = await _context.Appointments
            .AsNoTracking()
            .AnyAsync(a =>
                a.PatientId == dependentLink.DependentPatientId &&
                (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.CheckedIn),
                cancellationToken);

        if (hasActiveAppointments)
        {
            return ServiceResult<bool>.Failure(
                StatusCodes.Status409Conflict,
                "Cannot remove a dependent who has active appointments. Cancel or complete them first.");
        }

        // Remove only the guardian link; the underlying Patient record is preserved per BR-10.
        _context.Dependents.Remove(dependentLink);
        _context.AuditLogs.Add(CreateAuditLog(
            guardianUserId,
            "DependentRemoved",
            nameof(Dependent),
            dependentLink.Id,
            new { dependentPatientId = dependentLink.DependentPatientId }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(StatusCodes.Status200OK, true);
    }

    public async Task<ServiceResult<IReadOnlyList<PatientVisitHistoryItemDto>>> GetOwnVisitHistoryAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var patientId = await _context.Patients
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (patientId is null)
        {
            return ServiceResult<IReadOnlyList<PatientVisitHistoryItemDto>>.Failure(
                StatusCodes.Status404NotFound,
                "Patient profile not found.");
        }

        return await GetPatientVisitHistoryAsync(patientId.Value, userId, UserRole.Patient, cancellationToken);
    }

    public async Task<ServiceResult<IReadOnlyList<PatientVisitHistoryItemDto>>> GetPatientVisitHistoryAsync(
        Guid patientId,
        Guid callerUserId,
        UserRole callerRole,
        CancellationToken cancellationToken = default)
    {
        var patientExists = await _context.Patients
            .AsNoTracking()
            .AnyAsync(p => p.Id == patientId, cancellationToken);

        if (!patientExists)
        {
            return ServiceResult<IReadOnlyList<PatientVisitHistoryItemDto>>.Failure(
                StatusCodes.Status404NotFound,
                "Patient not found.");
        }

        var canIncludeAllNotesForPatient = callerRole == UserRole.Patient;

        var history = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.StartTime)
            .Select(a => new PatientVisitHistoryItemDto
            {
                AppointmentId = a.Id,
                DoctorId = a.DoctorId,
                DoctorName = a.Doctor.User.FullName,
                SpecialtyName = a.Doctor.Specialty.Name,
                StartTimeUtc = a.StartTime,
                EndTimeUtc = a.EndTime,
                Status = a.Status,
                VisitReason = a.VisitReason,
                CancellationReason = a.CancellationReason,
                // Enforce BR-11: Receptionist & Admin never receive VisitSummary;
                // Doctors only receive VisitSummary for their own visits.
                VisitSummary = a.VisitNote != null &&
                    (canIncludeAllNotesForPatient || (callerRole == UserRole.Doctor && a.Doctor.UserId == callerUserId))
                    ? a.VisitNote.Note
                    : null
            })
            .ToListAsync(cancellationToken);

        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            "PatientVisitHistoryViewed",
            nameof(Patient),
            patientId,
            new { patientId, viewedByRole = callerRole.ToString() }));
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<PatientVisitHistoryItemDto>>.Success(
            StatusCodes.Status200OK,
            history);
    }

    private static bool IsValidPastDate(DateOnly dateOfBirth)
    {
        var todayUtc = DateOnly.FromDateTime(DateTime.UtcNow);
        return dateOfBirth < todayUtc && dateOfBirth >= todayUtc.AddYears(-130);
    }

    private static PatientProfileResponseDto MapToProfileDto(Patient patient)
    {
        return new PatientProfileResponseDto
        {
            PatientId = patient.Id,
            UserId = patient.UserId,
            FullName = patient.FullName ?? patient.User?.FullName ?? string.Empty,
            Email = patient.User?.Email,
            PhoneNumber = patient.PhoneNumber ?? patient.User?.PhoneNumber,
            DateOfBirth = patient.DateOfBirth,
            Gender = patient.Gender,
            IsWalkIn = patient.UserId is null,
            CreatedAt = patient.CreatedAt
        };
    }

    private static DependentResponseDto MapToDependentDto(Dependent link, Patient dependentPatient)
    {
        return new DependentResponseDto
        {
            DependentId = link.Id,
            DependentPatientId = dependentPatient.Id,
            FullName = dependentPatient.FullName ?? string.Empty,
            PhoneNumber = dependentPatient.PhoneNumber,
            DateOfBirth = dependentPatient.DateOfBirth,
            Gender = dependentPatient.Gender,
            Relationship = link.Relationship,
            CreatedAt = link.CreatedAt
        };
    }

    private static AuditLog CreateAuditLog(
        Guid userId,
        string action,
        string entityName,
        Guid entityId,
        object details)
    {
        return new AuditLog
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
}
