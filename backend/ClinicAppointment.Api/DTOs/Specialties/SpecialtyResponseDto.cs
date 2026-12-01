namespace ClinicAppointment.Api.DTOs.Specialties;

/// <summary>
/// Represents a medical specialty and whether it is currently active.
/// </summary>
public class SpecialtyResponseDto
{
    public Guid SpecialtyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int DoctorCount { get; set; }
}
