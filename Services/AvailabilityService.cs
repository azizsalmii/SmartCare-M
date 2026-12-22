using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;
using SmartCare.API.Models;

namespace SmartCare.API.Services;

public interface IAvailabilityService
{
    Task<AvailabilityDto> GetMineAsync(CancellationToken cancellationToken);
    Task<AvailabilityDto> GetForDoctorAsync(int doctorId, CancellationToken cancellationToken);
    Task<AvailabilityDto> ReplaceMineAsync(ReplaceAvailabilityRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<AbsenceDto>> GetAbsencesAsync(CancellationToken cancellationToken);
    Task<AbsenceDto> AddAbsenceAsync(CreateAbsenceRequest request, CancellationToken cancellationToken);
    Task DeleteAbsenceAsync(int id, CancellationToken cancellationToken);
}

public sealed class AvailabilityService : IAvailabilityService
{
    private readonly SmartCareDbContext _db;
    private readonly ICurrentUserService _current;
    private readonly ClinicTime _clinic;
    private readonly ScheduleGuard _schedule;

    public AvailabilityService(SmartCareDbContext db, ICurrentUserService current, ClinicTime clinic, ScheduleGuard schedule)
    {
        _db = db;
        _current = current;
        _clinic = clinic;
        _schedule = schedule;
    }

    public async Task<AvailabilityDto> GetMineAsync(CancellationToken cancellationToken)
    {
        var doctor = await LoadCurrentDoctorAsync(cancellationToken);
        return Map(doctor);
    }

    public async Task<AvailabilityDto> GetForDoctorAsync(int doctorId, CancellationToken cancellationToken)
    {
        var doctor = await _db.Doctors.AsNoTracking()
            .Include(item => item.User)
            .Include(item => item.Specialty)
            .Include(item => item.Availabilities)
            .FirstOrDefaultAsync(item => item.Id == doctorId && item.User.IsActive && item.Specialty.IsActive, cancellationToken)
            ?? throw AppException.NotFound("Médecin introuvable.");
        return Map(doctor);
    }

    public async Task<AvailabilityDto> ReplaceMineAsync(ReplaceAvailabilityRequest request, CancellationToken cancellationToken)
    {
        if (request.ConsultationDurationMinutes % 5 != 0)
        {
            throw AppException.Validation("La durée de consultation doit être un multiple de 5 minutes.");
        }

        ScheduleGuard.EnsureWindows(request.Windows);
        var doctor = await _db.Doctors
            .Include(item => item.Availabilities)
            .Include(item => item.Absences)
            .FirstAsync(item => item.UserId == _current.UserId, cancellationToken);

        var windows = request.Windows.Select(window => new TimeWindow(window.DayOfWeek, window.Start, window.End)).ToList();
        await _schedule.EnsureFutureAppointmentsFitAsync(doctor, request.ConsultationDurationMinutes, windows, cancellationToken);

        _db.DoctorAvailabilities.RemoveRange(doctor.Availabilities);
        doctor.ConsultationDurationMinutes = request.ConsultationDurationMinutes;
        foreach (var window in request.Windows)
        {
            _db.DoctorAvailabilities.Add(new DoctorAvailability
            {
                DoctorId = doctor.Id,
                DayOfWeek = window.DayOfWeek,
                StartTime = window.Start,
                EndTime = window.End
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await _db.Entry(doctor).Collection(item => item.Availabilities).LoadAsync(cancellationToken);
        return Map(doctor);
    }

    public async Task<IReadOnlyList<AbsenceDto>> GetAbsencesAsync(CancellationToken cancellationToken)
    {
        var doctorId = await CurrentDoctorIdAsync(cancellationToken);
        return await _db.DoctorAbsences.AsNoTracking()
            .Where(absence => absence.DoctorId == doctorId)
            .OrderByDescending(absence => absence.StartsOn)
            .Select(absence => new AbsenceDto(absence.Id, absence.StartsOn, absence.EndsOn, absence.Reason))
            .ToListAsync(cancellationToken);
    }

    public async Task<AbsenceDto> AddAbsenceAsync(CreateAbsenceRequest request, CancellationToken cancellationToken)
    {
        if (request.EndsOn < request.StartsOn)
        {
            throw AppException.Validation("La fin de l'absence doit être après le début.");
        }

        if (request.EndsOn.DayNumber - request.StartsOn.DayNumber > 366)
        {
            throw AppException.Validation("Une absence ne peut pas dépasser 366 jours.");
        }

        var doctor = await LoadCurrentDoctorAsync(cancellationToken);
        var overlaps = await _db.Appointments.AnyAsync(appointment =>
            appointment.DoctorId == doctor.Id
            && appointment.EndsAtUtc > _clinic.UtcNow
            && (appointment.Status == AppointmentStatus.Pending || appointment.Status == AppointmentStatus.Accepted)
            && appointment.ClinicDate >= request.StartsOn
            && appointment.ClinicDate <= request.EndsOn, cancellationToken);

        if (overlaps)
        {
            throw AppException.Conflict("Des rendez-vous à venir occupent cette période. Traitez-les avant de déclarer l'absence.", "schedule_conflict");
        }

        var absence = new DoctorAbsence
        {
            DoctorId = doctor.Id,
            StartsOn = request.StartsOn,
            EndsOn = request.EndsOn,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim()
        };
        _db.DoctorAbsences.Add(absence);
        await _db.SaveChangesAsync(cancellationToken);
        return new AbsenceDto(absence.Id, absence.StartsOn, absence.EndsOn, absence.Reason);
    }

    public async Task DeleteAbsenceAsync(int id, CancellationToken cancellationToken)
    {
        var doctorId = await CurrentDoctorIdAsync(cancellationToken);
        var absence = await _db.DoctorAbsences.FirstOrDefaultAsync(item => item.Id == id && item.DoctorId == doctorId, cancellationToken)
                      ?? throw AppException.NotFound("Absence introuvable.");
        _db.DoctorAbsences.Remove(absence);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<int> CurrentDoctorIdAsync(CancellationToken cancellationToken)
    {
        if (_current.Role != UserRole.Doctor)
        {
            throw AppException.Forbidden();
        }

        var id = await _db.Doctors.Where(doctor => doctor.UserId == _current.UserId).Select(doctor => (int?)doctor.Id).FirstOrDefaultAsync(cancellationToken);
        return id ?? throw AppException.Forbidden();
    }

    private async Task<Doctor> LoadCurrentDoctorAsync(CancellationToken cancellationToken)
    {
        if (_current.Role != UserRole.Doctor)
        {
            throw AppException.Forbidden();
        }

        return await _db.Doctors.Include(doctor => doctor.Availabilities).Include(doctor => doctor.Absences)
            .FirstOrDefaultAsync(doctor => doctor.UserId == _current.UserId, cancellationToken)
            ?? throw AppException.Forbidden();
    }

    private static AvailabilityDto Map(Doctor doctor) => new(
        doctor.Id,
        doctor.ConsultationDurationMinutes,
        doctor.Availabilities
            .OrderBy(window => window.DayOfWeek)
            .ThenBy(window => window.StartTime)
            .Select(window => new AvailabilityWindowDto { DayOfWeek = window.DayOfWeek, Start = window.StartTime, End = window.EndTime })
            .ToList());
}
