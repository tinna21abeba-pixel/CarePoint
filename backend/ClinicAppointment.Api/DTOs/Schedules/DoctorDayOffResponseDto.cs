using ClinicAppointment.Api.Models.Enums;

namespace ClinicAppointment.Api.DTOs.Schedules;

public class AffectedAppointmentSummaryDto
{
    public Guid AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public AppointmentStatus Status { get; set; }
}

/// <summary>
/// Represents a recorded doctor day off and any active appointments overlapping that leave range.
/// </summary>
public class DoctorDayOffResponseDto
{
    public Guid DayOffId { get; set; }
    public Guid DoctorId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
    public IReadOnlyList<AffectedAppointmentSummaryDto> AffectedAppointments { get; set; } = Array.Empty<AffectedAppointmentSummaryDto>();
}
