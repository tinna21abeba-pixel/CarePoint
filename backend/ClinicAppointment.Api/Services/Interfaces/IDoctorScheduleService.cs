using ClinicAppointment.Api.DTOs.Schedules;

namespace ClinicAppointment.Api.Services.Interfaces;

/// <summary>
/// Manages doctor weekly working schedules, days off, and daily/weekly agendas.
/// </summary>
public interface IDoctorScheduleService
{
    Task<ServiceResult<Guid>> GetDoctorIdByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<DoctorScheduleResponseDto>>> GetSchedulesAsync(
        Guid doctorId,
        bool includeInactive = false,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DoctorScheduleResponseDto>> CreateScheduleAsync(
        Guid callerUserId,
        Guid doctorId,
        UpsertDoctorScheduleRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DoctorScheduleResponseDto>> UpdateScheduleAsync(
        Guid callerUserId,
        Guid doctorId,
        Guid scheduleId,
        UpsertDoctorScheduleRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> DeleteScheduleAsync(
        Guid callerUserId,
        Guid doctorId,
        Guid scheduleId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<DoctorDayOffResponseDto>>> GetDaysOffAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DoctorDayOffResponseDto>> AddDayOffAsync(
        Guid callerUserId,
        Guid doctorId,
        CreateDoctorDayOffRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> DeleteDayOffAsync(
        Guid callerUserId,
        Guid doctorId,
        Guid dayOffId,
        CancellationToken cancellationToken = default);

    Task<bool> IsDoctorOnDayOffAsync(
        Guid doctorId,
        DateOnly date,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DoctorDailyAgendaDto>> GetDailyAgendaAsync(
        Guid doctorId,
        DateOnly? date,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<DoctorWeeklyAgendaDto>> GetWeeklyAgendaAsync(
        Guid doctorId,
        DateOnly? weekStartDate,
        CancellationToken cancellationToken = default);
}
