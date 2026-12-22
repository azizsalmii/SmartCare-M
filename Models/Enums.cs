namespace SmartCare.API.Models;

public enum UserRole
{
    Patient = 0,
    Doctor = 1,
    Admin = 2
}

public enum AppointmentStatus
{
    Pending = 0,
    Accepted = 1,
    Rejected = 2,
    Cancelled = 3,
    Completed = 4,
    NoShow = 5
}

public enum NotificationType
{
    AppointmentRequested = 0,
    AppointmentAccepted = 1,
    AppointmentRejected = 2,
    AppointmentCancelled = 3,
    AppointmentCompleted = 4,
    AppointmentNoShow = 5,
    AppointmentReminder = 6
}
