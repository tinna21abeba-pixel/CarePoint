using ClinicAppointment.Api.DTOs.Patients;
using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.Services.Interfaces;

public record ServiceResult<T>(
    bool Succeeded,
    int StatusCode,
    string? ErrorMessage = null,
    T? Data = default)
{
    public static ServiceResult<T> Success(int statusCode, T data) =>
        new(true, statusCode, null, data);

    public static ServiceResult<T> Failure(int statusCode, string errorMessage) =>
        new(false, statusCode, errorMessage);
}

/// <summary>
/// Manages patient profiles, walk-in registrations, dependents, and visit history.
/// </summary>
public interface IPatientService
{
    Task<ServiceResult<PatientProfileResponseDto>> GetOwnProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PatientProfileResponseDto>> UpdateOwnProfileAsync(
        Guid userId,
        UpdatePatientProfileRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PatientProfileResponseDto>> GetPatientByIdAsync(
        Guid patientId,
        Guid? callerUserId = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PatientProfileResponseDto>> RegisterWalkInPatientAsync(
        Guid receptionistUserId,
        RegisterWalkInPatientRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<DependentResponseDto>>> GetDependentsAsync(
        Guid guardianUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DependentResponseDto>> AddDependentAsync(
        Guid guardianUserId,
        CreateDependentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DependentResponseDto>> UpdateDependentAsync(
        Guid guardianUserId,
        Guid dependentId,
        UpdateDependentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> RemoveDependentAsync(
        Guid guardianUserId,
        Guid dependentId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<PatientVisitHistoryItemDto>>> GetOwnVisitHistoryAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<PatientVisitHistoryItemDto>>> GetPatientVisitHistoryAsync(
        Guid patientId,
        Guid callerUserId,
        UserRole callerRole,
        CancellationToken cancellationToken = default);
}
