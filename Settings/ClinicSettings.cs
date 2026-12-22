namespace SmartCare.API.Settings;

public class ClinicSettings
{
    public string TimeZoneId { get; set; } = "Africa/Tunis";
    public int NoShowGraceMinutes { get; set; } = 15;
    public int CancellationLeadMinutes { get; set; } = 120;
    public int BookingHorizonDays { get; set; } = 90;
    public int ReminderLeadHours { get; set; } = 24;
}
