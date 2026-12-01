using System.ComponentModel.DataAnnotations;

namespace ClinicAppointment.Api.Options;

/// <summary>
/// Configurable clinic scheduling and booking window rules.
/// </summary>
public class ClinicSettings
{
    public const string SectionName = "ClinicSettings";

    /// <summary>
    /// Maximum number of days in advance a patient can view/book slots (BR-05).
    /// </summary>
    [Range(1, 365)]
    public int MaxBookingDaysAhead { get; set; } = 60;

    /// <summary>
    /// Time zone used to interpret doctor working hours before converting slots to UTC (BR-09).
    /// </summary>
    [Required]
    public string TimeZoneId { get; set; } = "UTC";
}
