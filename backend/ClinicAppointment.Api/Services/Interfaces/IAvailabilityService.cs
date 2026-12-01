using ClinicAppointment.Api.DTOs.Availability;

namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Calculates available appointment slots while enforcing working hours, days off,
/// booking window limits, and doctor/patient overlap rules.
/// </summary>
public interface IAvailabilityService
{
    Task<ServiceResult<AvailableSlotsResponseDto>> GetAvailableSlotsAsync(
        Guid doctorId,
        DateOnly date,
        Guid? patientId = null,
        Guid? callerUserId = null,
        CancellationToken cancellationToken = default);
}
