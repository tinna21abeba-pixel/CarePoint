using ClinicAppointment.Api.DTOs.Doctors;
using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Manages doctor profiles, searching by name, and filtering by specialty.
/// </summary>
public interface IDoctorService
{
    Task<ServiceResult<IReadOnlyList<DoctorSummaryResponseDto>>> SearchDoctorsAsync(
        string? name,
        Guid? specialtyId,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DoctorDetailResponseDto>> GetDoctorByIdAsync(
        Guid doctorId,
        Guid? callerUserId,
        UserRole? callerRole,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DoctorDetailResponseDto>> CreateDoctorAsync(
        Guid adminUserId,
        CreateDoctorRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DoctorDetailResponseDto>> UpdateDoctorAsync(
        Guid callerUserId,
        UserRole callerRole,
        Guid doctorId,
        UpdateDoctorRequestDto request,
        CancellationToken cancellationToken = default);
}
