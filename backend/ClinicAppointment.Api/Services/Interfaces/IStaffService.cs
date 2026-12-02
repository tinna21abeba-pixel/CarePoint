using ClinicAppointment.Api.DTOs.Staff;
using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Admin-only management of clinic staff accounts (Receptionist, Admin, and account activation/deactivation).
/// </summary>
public interface IStaffService
{
    Task<ServiceResult<IReadOnlyList<StaffAccountResponseDto>>> GetStaffAccountsAsync(
        UserRole? roleFilter = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<StaffAccountResponseDto>> CreateStaffAccountAsync(
        Guid adminUserId,
        CreateStaffRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<StaffAccountResponseDto>> SetUserActiveStatusAsync(
        Guid adminUserId,
        Guid targetUserId,
        bool isActive,
        CancellationToken cancellationToken = default);
}
