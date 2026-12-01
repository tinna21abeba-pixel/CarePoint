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
    /// Minimum hours before an appointment that a patient can cancel or reschedule (BR-06).
    /// </summary>
    [Range(0, 168)]
    public int CancelRescheduleCutoffHours { get; set; } = 2;

    /// <summary>
    /// Time zone used to interpret doctor working hours before converting slots to UTC (BR-09).
    /// </summary>
    [Required]
    public string TimeZoneId { get; set; } = "UTC";
}
