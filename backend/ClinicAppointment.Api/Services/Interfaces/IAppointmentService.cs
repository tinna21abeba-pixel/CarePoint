using ClinicAppointment.Api.DTOs.Appointments;
using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Manages appointment booking, viewing, cancellation, rescheduling, and lifecycle transitions.
/// </summary>
public interface IAppointmentService
{
    Task<ServiceResult<AppointmentResponseDto>> BookAppointmentAsync(
        Guid callerUserId,
        UserRole callerRole,
        CreateAppointmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<AppointmentResponseDto>>> GetAppointmentsAsync(
        Guid callerUserId,
        UserRole callerRole,
        AppointmentStatus? status = null,
        Guid? doctorId = null,
        Guid? patientId = null,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AppointmentResponseDto>> GetAppointmentByIdAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AppointmentResponseDto>> CancelAppointmentAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid appointmentId,
        CancelAppointmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AppointmentResponseDto>> RescheduleAppointmentAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid appointmentId,
        RescheduleAppointmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AppointmentResponseDto>> CheckInAsync(
        Guid callerUserId,
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AppointmentResponseDto>> CompleteAsync(
        Guid callerUserId,
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AppointmentResponseDto>> MarkNoShowAsync(
        Guid callerUserId,
        Guid appointmentId,
        CancellationToken cancellationToken = default);
}
