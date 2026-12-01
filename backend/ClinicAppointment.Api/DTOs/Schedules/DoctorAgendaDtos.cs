using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Schedules;

public class AgendaAppointmentItemDto
{
    public Guid AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public AppointmentStatus Status { get; set; }
    public string? VisitReason { get; set; }
}

public class DoctorDailyAgendaDto
{
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public bool IsDayOff { get; set; }
    public string? DayOffReason { get; set; }
    public IReadOnlyList<DoctorScheduleResponseDto> WorkingSchedules { get; set; } = Array.Empty<DoctorScheduleResponseDto>();
    public IReadOnlyList<AgendaAppointmentItemDto> Appointments { get; set; } = Array.Empty<AgendaAppointmentItemDto>();
}

public class DoctorWeeklyAgendaDto
{
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public DateOnly WeekStartDate { get; set; }
    public DateOnly WeekEndDate { get; set; }
    public IReadOnlyList<DoctorDailyAgendaDto> Days { get; set; } = Array.Empty<DoctorDailyAgendaDto>();
}
