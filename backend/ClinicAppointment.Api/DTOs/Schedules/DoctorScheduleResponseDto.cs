namespace ClinicAppointment.Api.DTOs.Schedules;

/// <summary>
/// Represents a recurring weekly schedule block for a doctor.
/// </summary>
public class DoctorScheduleResponseDto
{
    public Guid ScheduleId { get; set; }
    public Guid DoctorId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int AppointmentDuration { get; set; }
    public bool IsActive { get; set; }
}
