namespace ClinicAppointment.Api.DTOs.Doctors;

/// <summary>
/// Public clinic directory summary for searching and filtering doctors.
/// </summary>
public class DoctorSummaryResponseDto
{
    public Guid DoctorId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public Guid SpecialtyId { get; set; }
    public string SpecialtyName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? PhotoUrl { get; set; }
    public bool IsActive { get; set; }
}
