namespace ClinicAppointment.Api.DTOs.Availability;

public class AvailableSlotDto
{
    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public int DurationMinutes { get; set; }
}

/// <summary>
/// Represents calculated free appointment slots for a doctor on a given date.
/// </summary>
public class AvailableSlotsResponseDto
{
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public bool IsDayOff { get; set; }
    public string? UnavailableReason { get; set; }
    public IReadOnlyList<AvailableSlotDto> Slots { get; set; } = Array.Empty<AvailableSlotDto>();
}
