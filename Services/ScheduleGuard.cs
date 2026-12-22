using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;
using SmartCare.API.Models;

namespace SmartCare.API.Services;

public sealed class ScheduleGuard
{
    private readonly SmartCareDbContext _db;
    private readonly ClinicTime _clinic;

    public ScheduleGuard(SmartCareDbContext db, ClinicTime clinic)
    {
        _db = db;
        _clinic = clinic;
    }

    public async Task<Doctor> RequireBookableDoctorAsync(int doctorId, CancellationToken cancellationToken)
    {
        var doctor = await _db.Doctors
            .Include(item => item.User)
            .Include(item => item.Specialty)
            .Include(item => item.Availabilities)
            .Include(item => item.Absences)
            .FirstOrDefaultAsync(item => item.Id == doctorId, cancellationToken);

        if (doctor is null || !doctor.User.IsActive || !doctor.Specialty.IsActive)
        {
            throw AppException.NotFound("Médecin introuvable.");
        }

        return doctor;
    }

    public async Task<IReadOnlyList<(DateTime StartUtc, DateTime EndUtc)>> AvailableSlotsAsync(
        Doctor doctor,
        DateOnly date,
        DateTime utcNow,
        int? ignoreAppointmentId,
        CancellationToken cancellationToken)
    {
        var rows = await _db.Appointments.AsNoTracking()
            .Where(appointment => appointment.DoctorId == doctor.Id
                                  && appointment.ClinicDate == date
                                  && appointment.Id != ignoreAppointmentId
                                  && (appointment.Status == AppointmentStatus.Pending || appointment.Status == AppointmentStatus.Accepted))
            .Select(appointment => new { appointment.StartsAtUtc, appointment.EndsAtUtc, appointment.Id })
            .ToListAsync(cancellationToken);
        var busy = rows.Select(appointment => new BusyInterval(
            DateTime.SpecifyKind(appointment.StartsAtUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(appointment.EndsAtUtc, DateTimeKind.Utc),
            appointment.Id)).ToList();

        return SlotPlanner.GetSlots(
            date,
            doctor.ConsultationDurationMinutes,
            ToWindows(doctor.Availabilities),
            IsAbsent(doctor, date),
            busy,
            utcNow,
            _clinic.ToUtc);
    }

    public async Task EnsureFutureAppointmentsFitAsync(Doctor doctor, int durationMinutes, IReadOnlyList<TimeWindow> windows, CancellationToken cancellationToken)
    {
        var now = _clinic.UtcNow;
        var future = await _db.Appointments.AsNoTracking()
            .Where(appointment => appointment.DoctorId == doctor.Id
                                  && appointment.EndsAtUtc > now
                                  && (appointment.Status == AppointmentStatus.Pending || appointment.Status == AppointmentStatus.Accepted))
            .ToListAsync(cancellationToken);

        foreach (var appointment in future)
        {
            var absent = IsAbsent(doctor, appointment.ClinicDate);
            var slots = SlotPlanner.GetSlots(appointment.ClinicDate, durationMinutes, windows, absent, [], DateTime.MinValue, _clinic.ToUtc);
            var start = DateTime.SpecifyKind(appointment.StartsAtUtc, DateTimeKind.Utc);
            if (!slots.Any(slot => SameMinute(slot.StartUtc, start)))
            {
                throw AppException.Conflict("Des rendez-vous à venir ne correspondent plus à ce planning.", "schedule_conflict");
            }
        }
    }

    public static void EnsureWindows(IReadOnlyList<AvailabilityWindowDto> windows)
    {
        if (windows.Count > 21)
        {
            throw AppException.Validation("Le nombre de plages horaires est trop élevé.");
        }

        foreach (var window in windows)
        {
            if (window.End <= window.Start)
            {
                throw AppException.Validation("L'heure de fin doit être après l'heure de début.");
            }
        }

        foreach (var group in windows.GroupBy(window => window.DayOfWeek))
        {
            var ordered = group.OrderBy(window => window.Start).ToList();
            for (var index = 1; index < ordered.Count; index++)
            {
                if (ordered[index].Start < ordered[index - 1].End)
                {
                    throw AppException.Validation("Les plages horaires se chevauchent.");
                }
            }
        }
    }

    public static IReadOnlyList<TimeWindow> ToWindows(IEnumerable<DoctorAvailability> windows) =>
        windows.Select(window => new TimeWindow(window.DayOfWeek, window.StartTime, window.EndTime)).ToList();

    public static bool IsAbsent(Doctor doctor, DateOnly date) =>
        doctor.Absences.Any(absence => date >= absence.StartsOn && date <= absence.EndsOn);

    public static bool SameMinute(DateTime left, DateTime right) =>
        left.Year == right.Year && left.Month == right.Month && left.Day == right.Day && left.Hour == right.Hour && left.Minute == right.Minute;
}
