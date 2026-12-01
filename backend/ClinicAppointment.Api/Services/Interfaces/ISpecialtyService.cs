using ClinicAppointment.Api.DTOs.Specialties;

namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Manages medical specialties, including soft-deactivation when referenced by doctors.
/// </summary>
public interface ISpecialtyService
{
    Task<ServiceResult<IReadOnlyList<SpecialtyResponseDto>>> GetSpecialtiesAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<SpecialtyResponseDto>> GetSpecialtyByIdAsync(
        Guid specialtyId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<SpecialtyResponseDto>> CreateSpecialtyAsync(
        Guid adminUserId,
        CreateSpecialtyRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<SpecialtyResponseDto>> UpdateSpecialtyAsync(
        Guid adminUserId,
        Guid specialtyId,
        UpdateSpecialtyRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<SpecialtyResponseDto>> DeactivateSpecialtyAsync(
        Guid adminUserId,
        Guid specialtyId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<string>> DeleteOrDeactivateSpecialtyAsync(
        Guid adminUserId,
        Guid specialtyId,
        CancellationToken cancellationToken = default);
}
