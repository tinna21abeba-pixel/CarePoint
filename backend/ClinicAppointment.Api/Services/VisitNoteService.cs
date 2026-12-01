using System.Text.Json;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.VisitNotes;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Services;

public class VisitNoteService : IVisitNoteService
{
    private readonly ApplicationDbContext _context;

    public VisitNoteService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<VisitNoteResponseDto>> CreateVisitNoteAsync(
        Guid callerUserId,
        UserRole callerRole,
        CreateVisitNoteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (callerRole != UserRole.Doctor)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status403Forbidden,
                "Only the treating doctor can create visit notes.");
        }

        var trimmedNote = request.Note.Trim();
        if (string.IsNullOrWhiteSpace(trimmedNote))
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Visit note text cannot be empty.");
        }

        var appointment = await _context.Appointments
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.VisitNote)
            .FirstOrDefaultAsync(a => a.Id == request.AppointmentId, cancellationToken);

        if (appointment is null)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Appointment not found.");
        }

        if (appointment.Doctor.UserId != callerUserId)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status403Forbidden,
                "Only the treating doctor can write a visit note for this appointment.");
        }

        if (appointment.Status != AppointmentStatus.Completed)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Visit notes can only be written for completed appointments.");
        }

        if (appointment.VisitNote is not null)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status409Conflict,
                "A visit note already exists for this appointment. Update the existing note instead.");
        }

        var visitNote = new VisitNote
        {
            Id = Guid.NewGuid(),
            AppointmentId = appointment.Id,
            DoctorId = appointment.DoctorId,
            PatientId = appointment.PatientId,
            Note = trimmedNote,
            CreatedAt = DateTime.UtcNow
        };

        _context.VisitNotes.Add(visitNote);
        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            "VisitNoteCreated",
            visitNote.Id,
            new { visitNoteId = visitNote.Id, appointmentId = appointment.Id }));

        await _context.SaveChangesAsync(cancellationToken);

        visitNote.Appointment = appointment;
        visitNote.Doctor = appointment.Doctor;
        visitNote.Patient = appointment.Patient;

        return ServiceResult<VisitNoteResponseDto>.Success(
            StatusCodes.Status201Created,
            MapToDto(visitNote));
    }

    public async Task<ServiceResult<VisitNoteResponseDto>> UpdateVisitNoteAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid visitNoteId,
        UpdateVisitNoteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (callerRole != UserRole.Doctor)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status403Forbidden,
                "Only the treating doctor can update visit notes.");
        }

        var trimmedNote = request.Note.Trim();
        if (string.IsNullOrWhiteSpace(trimmedNote))
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Visit note text cannot be empty.");
        }

        var visitNote = await _context.VisitNotes
            .Include(vn => vn.Appointment)
            .Include(vn => vn.Doctor).ThenInclude(d => d.User)
            .Include(vn => vn.Patient).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(vn => vn.Id == visitNoteId, cancellationToken);

        if (visitNote is null)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Visit note not found.");
        }

        if (visitNote.Doctor.UserId != callerUserId)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status403Forbidden,
                "Doctors can only update their own visit notes.");
        }

        visitNote.Note = trimmedNote;
        visitNote.UpdatedAt = DateTime.UtcNow;

        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            "VisitNoteUpdated",
            visitNote.Id,
            new { visitNoteId = visitNote.Id, appointmentId = visitNote.AppointmentId }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<VisitNoteResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToDto(visitNote));
    }

    public async Task<ServiceResult<VisitNoteResponseDto>> GetVisitNoteByIdAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid visitNoteId,
        CancellationToken cancellationToken = default)
    {
        if (callerRole is UserRole.Receptionist or UserRole.Admin)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status403Forbidden,
                "Receptionists and Admins are not permitted to read visit notes.");
        }

        var visitNote = await _context.VisitNotes
            .AsNoTracking()
            .Include(vn => vn.Appointment)
            .Include(vn => vn.Doctor).ThenInclude(d => d.User)
            .Include(vn => vn.Patient).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(vn => vn.Id == visitNoteId, cancellationToken);

        return await AuthorizeAndReturnNoteAsync(callerUserId, callerRole, visitNote, cancellationToken);
    }

    public async Task<ServiceResult<VisitNoteResponseDto>> GetVisitNoteByAppointmentIdAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        if (callerRole is UserRole.Receptionist or UserRole.Admin)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status403Forbidden,
                "Receptionists and Admins are not permitted to read visit notes.");
        }

        var visitNote = await _context.VisitNotes
            .AsNoTracking()
            .Include(vn => vn.Appointment)
            .Include(vn => vn.Doctor).ThenInclude(d => d.User)
            .Include(vn => vn.Patient).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(vn => vn.AppointmentId == appointmentId, cancellationToken);

        return await AuthorizeAndReturnNoteAsync(callerUserId, callerRole, visitNote, cancellationToken);
    }

    public async Task<ServiceResult<IReadOnlyList<VisitNoteResponseDto>>> GetMyVisitNotesAsync(
        Guid callerUserId,
        UserRole callerRole,
        CancellationToken cancellationToken = default)
    {
        if (callerRole is UserRole.Receptionist or UserRole.Admin)
        {
            return ServiceResult<IReadOnlyList<VisitNoteResponseDto>>.Failure(
                StatusCodes.Status403Forbidden,
                "Receptionists and Admins are not permitted to read visit notes.");
        }

        var query = _context.VisitNotes.AsNoTracking().AsQueryable();

        if (callerRole == UserRole.Doctor)
        {
            query = query.Where(vn => vn.Doctor.UserId == callerUserId);
        }
        else if (callerRole == UserRole.Patient)
        {
            query = query.Where(vn => vn.Patient.UserId == callerUserId);
        }
        else
        {
            return ServiceResult<IReadOnlyList<VisitNoteResponseDto>>.Failure(
                StatusCodes.Status403Forbidden,
                "Access denied.");
        }

        var notes = await query
            .OrderByDescending(vn => vn.CreatedAt)
            .Select(vn => new VisitNoteResponseDto
            {
                VisitNoteId = vn.Id,
                AppointmentId = vn.AppointmentId,
                DoctorId = vn.DoctorId,
                DoctorName = vn.Doctor.User.FullName,
                PatientId = vn.PatientId,
                PatientName = vn.Patient.FullName ?? (vn.Patient.User != null ? vn.Patient.User.FullName : string.Empty),
                AppointmentStartTimeUtc = vn.Appointment.StartTime,
                Note = vn.Note,
                CreatedAt = vn.CreatedAt,
                UpdatedAt = vn.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<VisitNoteResponseDto>>.Success(
            StatusCodes.Status200OK,
            notes);
    }

    private async Task<ServiceResult<VisitNoteResponseDto>> AuthorizeAndReturnNoteAsync(
        Guid callerUserId,
        UserRole callerRole,
        VisitNote? visitNote,
        CancellationToken cancellationToken)
    {
        if (visitNote is null)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status404NotFound,
                "Visit note not found.");
        }

        var isAuthorized = (callerRole == UserRole.Doctor && visitNote.Doctor.UserId == callerUserId) ||
                           (callerRole == UserRole.Patient && visitNote.Patient.UserId == callerUserId);

        if (!isAuthorized)
        {
            return ServiceResult<VisitNoteResponseDto>.Failure(
                StatusCodes.Status403Forbidden,
                "Only the treating doctor and the patient can read this visit note.");
        }

        _context.AuditLogs.Add(CreateAuditLog(
            callerUserId,
            "VisitNoteViewed",
            visitNote.Id,
            new { visitNoteId = visitNote.Id, appointmentId = visitNote.AppointmentId, viewedByRole = callerRole.ToString() }));

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<VisitNoteResponseDto>.Success(
            StatusCodes.Status200OK,
            MapToDto(visitNote));
    }

    private static VisitNoteResponseDto MapToDto(VisitNote visitNote) =>
        new()
        {
            VisitNoteId = visitNote.Id,
            AppointmentId = visitNote.AppointmentId,
            DoctorId = visitNote.DoctorId,
            DoctorName = visitNote.Doctor.User.FullName,
            PatientId = visitNote.PatientId,
            PatientName = visitNote.Patient.FullName ?? visitNote.Patient.User?.FullName ?? string.Empty,
            AppointmentStartTimeUtc = visitNote.Appointment.StartTime,
            Note = visitNote.Note,
            CreatedAt = visitNote.CreatedAt,
            UpdatedAt = visitNote.UpdatedAt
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
            EntityName = nameof(VisitNote),
            EntityId = entityId,
            CreatedAt = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(details)
        };
}
