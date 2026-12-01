using ClinicAppointment.Api.DTOs.VisitNotes;
using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Manages private clinical visit notes with strict role and ownership enforcement (BR-11).
/// </summary>
public interface IVisitNoteService
{
    Task<ServiceResult<VisitNoteResponseDto>> CreateVisitNoteAsync(
        Guid callerUserId,
        UserRole callerRole,
        CreateVisitNoteRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<VisitNoteResponseDto>> UpdateVisitNoteAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid visitNoteId,
        UpdateVisitNoteRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<VisitNoteResponseDto>> GetVisitNoteByIdAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid visitNoteId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<VisitNoteResponseDto>> GetVisitNoteByAppointmentIdAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<VisitNoteResponseDto>>> GetMyVisitNotesAsync(
        Guid callerUserId,
        UserRole callerRole,
        CancellationToken cancellationToken = default);
}
