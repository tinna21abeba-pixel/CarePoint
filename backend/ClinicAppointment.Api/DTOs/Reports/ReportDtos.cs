namespace ClinicAppointment.Api.DTOs.Reports;

public class AppointmentsPerDayItemDto
{
    public DateOnly Date { get; set; }
    public int TotalAppointments { get; set; }
    public int ConfirmedCount { get; set; }
    public int CheckedInCount { get; set; }
    public int CompletedCount { get; set; }
    public int CancelledCount { get; set; }
    public int NoShowCount { get; set; }
}

public class BusiestDoctorItemDto
{
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string SpecialtyName { get; set; } = string.Empty;
    public int TotalAppointments { get; set; }
    public int ActiveOrCompletedAppointments { get; set; }
    public int CompletedAppointments { get; set; }
    public int CancelledAppointments { get; set; }
    public int NoShowAppointments { get; set; }
}

public class NewPatientsPerDayItemDto
{
    public DateOnly Date { get; set; }
    public int Count { get; set; }
}

public class ClinicReportSummaryDto
{
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public Guid? DoctorId { get; set; }
    public int TotalAppointments { get; set; }
    public int CompletedAppointments { get; set; }
    public int CancelledAppointments { get; set; }
    public int NoShowAppointments { get; set; }
    public decimal CancellationRatePercent { get; set; }
    public decimal NoShowRatePercent { get; set; }
    public int NewPatientsCount { get; set; }
    public IReadOnlyList<AppointmentsPerDayItemDto> AppointmentsPerDay { get; set; } = Array.Empty<AppointmentsPerDayItemDto>();
    public IReadOnlyList<BusiestDoctorItemDto> BusiestDoctors { get; set; } = Array.Empty<BusiestDoctorItemDto>();
    public IReadOnlyList<NewPatientsPerDayItemDto> NewPatientsPerDay { get; set; } = Array.Empty<NewPatientsPerDayItemDto>();
}
