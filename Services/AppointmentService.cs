using System.Data;
using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;
using SmartCare.API.Models;

namespace SmartCare.API.Services;

public interface IAppointmentService
{
    Task<AppointmentDto> CreateAsync(CreateAppointmentRequest request, CancellationToken cancellationToken);
    Task<PagedResult<AppointmentDto>> ListAsync(AppointmentStatus? status, DateOnly? from, DateOnly? to, bool upcoming, int page, int pageSize, CancellationToken cancellationToken);
    Task<AppointmentDto> GetAsync(int id, CancellationToken cancellationToken);
    Task<AppointmentDto> AcceptAsync(int id, CancellationToken cancellationToken);
    Task<AppointmentDto> RejectAsync(int id, DecisionNoteRequest request, CancellationToken cancellationToken);
    Task<AppointmentDto> CancelAsync(int id, DecisionNoteRequest request, CancellationToken cancellationToken);
    Task<AppointmentDto> CompleteAsync(int id, CancellationToken cancellationToken);
    Task<AppointmentDto> MarkNoShowAsync(int id, CancellationToken cancellationToken);
}

public sealed class AppointmentService : IAppointmentService
{
    private readonly SmartCareDbContext _db;
    private readonly ICurrentUserService _current;
    private readonly ClinicTime _clinic;
    private readonly ScheduleGuard _schedule;

    public AppointmentService(SmartCareDbContext db, ICurrentUserService current, ClinicTime clinic, ScheduleGuard schedule)
    {
        _db = db;
        _current = current;
        _clinic = clinic;
        _schedule = schedule;
    }

    public async Task<AppointmentDto> CreateAsync(CreateAppointmentRequest request, CancellationToken cancellationToken)
    {
        if (_current.Role != UserRole.Patient)
        {
            throw AppException.Forbidden();
        }

        var patient = await _db.Patients.FirstOrDefaultAsync(item => item.UserId == _current.UserId, cancellationToken)
                      ?? throw AppException.Forbidden();
        var doctor = await _schedule.RequireBookableDoctorAsync(request.DoctorId, cancellationToken);
        var start = _clinic.NormalizeUtc(request.StartsAtUtc);
        var end = start.AddMinutes(doctor.ConsultationDurationMinutes);
        var clinicDate = _clinic.ClinicDate(start);
        var today = _clinic.ClinicDate(_clinic.UtcNow);
        if (clinicDate > today.AddDays(_clinic.Settings.BookingHorizonDays))
        {
            throw AppException.Validation($"Un rendez-vous ne peut pas être pris au-delà de {_clinic.Settings.BookingHorizonDays} jours.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var slots = await _schedule.AvailableSlotsAsync(doctor, clinicDate, _clinic.UtcNow, null, cancellationToken);
        if (!slots.Any(slot => ScheduleGuard.SameMinute(slot.StartUtc, start)))
        {
            throw AppException.Conflict("Ce créneau n'est pas disponible.", ErrorCodes.SlotUnavailable);
        }

        var patientOverlap = await _db.Appointments.AnyAsync(appointment =>
            appointment.PatientId == patient.Id
            && (appointment.Status == AppointmentStatus.Pending || appointment.Status == AppointmentStatus.Accepted)
            && appointment.StartsAtUtc < end
            && appointment.EndsAtUtc > start, cancellationToken);
        if (patientOverlap)
        {
            throw AppException.Conflict("Vous avez déjà un rendez-vous sur ce créneau.", ErrorCodes.SlotTaken);
        }

        var appointment = new Appointment
        {
            PatientId = patient.Id,
            DoctorId = doctor.Id,
            StartsAtUtc = start,
            EndsAtUtc = end,
            ClinicDate = clinicDate,
            Status = AppointmentStatus.Pending,
            Reason = Clean(request.Reason),
            CreatedAtUtc = _clinic.UtcNow
        };
        _db.Appointments.Add(appointment);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            _db.Notifications.Add(Notification(
                doctor.UserId,
                NotificationType.AppointmentRequested,
                "Nouvelle demande de rendez-vous",
                "Un patient a demandé un rendez-vous.",
                appointment.Id));
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (DbErrors.IsUniqueViolation(exception))
        {
            throw AppException.Conflict("Ce créneau vient d'être réservé.", ErrorCodes.SlotTaken);
        }

        return await GetAsync(appointment.Id, cancellationToken);
    }

    public async Task<PagedResult<AppointmentDto>> ListAsync(AppointmentStatus? status, DateOnly? from, DateOnly? to, bool upcoming, int page, int pageSize, CancellationToken cancellationToken)
    {
        var (currentPage, size) = Paging.Normalize(page, pageSize);
        var query = Restrict(_db.Appointments.AsNoTracking());
        if (status is AppointmentStatus filtered)
        {
            query = query.Where(appointment => appointment.Status == filtered);
        }

        if (from is DateOnly fromDate)
        {
            query = query.Where(appointment => appointment.ClinicDate >= fromDate);
        }

        if (to is DateOnly toDate)
        {
            query = query.Where(appointment => appointment.ClinicDate <= toDate);
        }

        if (upcoming)
        {
            var now = _clinic.UtcNow;
            query = query.Where(appointment => appointment.StartsAtUtc >= now
                                               && (appointment.Status == AppointmentStatus.Pending || appointment.Status == AppointmentStatus.Accepted))
                .OrderBy(appointment => appointment.StartsAtUtc);
        }
        else
        {
            query = query.OrderByDescending(appointment => appointment.StartsAtUtc);
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.Skip((currentPage - 1) * size).Take(size).Select(Project()).ToListAsync(cancellationToken);
        Stamp(rows);
        return new PagedResult<AppointmentDto>(rows, currentPage, size, total);
    }

    public async Task<AppointmentDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        var row = await Restrict(_db.Appointments.AsNoTracking()).Where(appointment => appointment.Id == id).Select(Project()).FirstOrDefaultAsync(cancellationToken)
                  ?? throw AppException.NotFound("Rendez-vous introuvable.");
        Stamp([row]);
        return row;
    }

    public Task<AppointmentDto> AcceptAsync(int id, CancellationToken cancellationToken) =>
        ChangeAsync(id, async (appointment, cancellation) =>
        {
            EnsureDoctorOwns(appointment);
            if (appointment.Status != AppointmentStatus.Pending)
            {
                throw AppException.Conflict("Seule une demande en attente peut être acceptée.", ErrorCodes.InvalidStatus);
            }

            if (appointment.StartsAtUtc <= _clinic.UtcNow)
            {
                throw AppException.Conflict("Ce créneau est déjà passé.", ErrorCodes.SlotUnavailable);
            }

            var doctor = await _schedule.RequireBookableDoctorAsync(appointment.DoctorId, cancellation);
            var slots = await _schedule.AvailableSlotsAsync(doctor, appointment.ClinicDate, DateTime.MinValue, appointment.Id, cancellation);
            if (!slots.Any(slot => ScheduleGuard.SameMinute(slot.StartUtc, appointment.StartsAtUtc)))
            {
                throw AppException.Conflict("Ce créneau ne correspond plus aux disponibilités du médecin.", ErrorCodes.SlotUnavailable);
            }

            appointment.Status = AppointmentStatus.Accepted;
            appointment.DecidedAtUtc = _clinic.UtcNow;
            Notify(appointment.Patient.UserId, NotificationType.AppointmentAccepted, "Rendez-vous accepté", "Votre demande de rendez-vous a été acceptée.", appointment.Id);
        }, cancellationToken);

    public Task<AppointmentDto> RejectAsync(int id, DecisionNoteRequest request, CancellationToken cancellationToken) =>
        ChangeAsync(id, (appointment, _) =>
        {
            EnsureDoctorOwns(appointment);
            if (appointment.Status != AppointmentStatus.Pending)
            {
                throw AppException.Conflict("Seule une demande en attente peut être refusée.", ErrorCodes.InvalidStatus);
            }

            appointment.Status = AppointmentStatus.Rejected;
            appointment.DecisionNote = Clean(request.Note);
            appointment.DecidedAtUtc = _clinic.UtcNow;
            Notify(appointment.Patient.UserId, NotificationType.AppointmentRejected, "Rendez-vous refusé", "Votre demande de rendez-vous a été refusée.", appointment.Id);
            return Task.CompletedTask;
        }, cancellationToken);

    public Task<AppointmentDto> CancelAsync(int id, DecisionNoteRequest request, CancellationToken cancellationToken) =>
        ChangeAsync(id, (appointment, _) =>
        {
            EnsureCanCancel(appointment);
            if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Accepted))
            {
                throw AppException.Conflict("Ce rendez-vous ne peut plus être annulé.", ErrorCodes.InvalidStatus);
            }

            if (_current.Role == UserRole.Patient
                && appointment.Status == AppointmentStatus.Accepted
                && appointment.StartsAtUtc < _clinic.UtcNow.AddMinutes(_clinic.Settings.CancellationLeadMinutes))
            {
                throw AppException.Conflict(
                    $"Un rendez-vous accepté ne peut être annulé que jusqu'à {_clinic.Settings.CancellationLeadMinutes / 60} heures avant l'horaire.",
                    ErrorCodes.CancellationTooLate);
            }

            if (_current.Role != UserRole.Patient && appointment.StartsAtUtc <= _clinic.UtcNow)
            {
                throw AppException.Conflict("Un rendez-vous déjà commencé ne peut plus être annulé.");
            }

            appointment.Status = AppointmentStatus.Cancelled;
            appointment.DecisionNote = Clean(request.Note);
            appointment.DecidedAtUtc = _clinic.UtcNow;
            var recipient = _current.Role == UserRole.Patient ? appointment.Doctor.UserId : appointment.Patient.UserId;
            Notify(recipient, NotificationType.AppointmentCancelled, "Rendez-vous annulé", "Un rendez-vous a été annulé.", appointment.Id);
            return Task.CompletedTask;
        }, cancellationToken);

    public Task<AppointmentDto> CompleteAsync(int id, CancellationToken cancellationToken) =>
        ChangeAsync(id, (appointment, _) =>
        {
            EnsureDoctorOwns(appointment);
            if (appointment.Status != AppointmentStatus.Accepted)
            {
                throw AppException.Conflict("Seul un rendez-vous accepté peut être terminé.", ErrorCodes.InvalidStatus);
            }

            if (_clinic.UtcNow < appointment.StartsAtUtc)
            {
                throw AppException.Conflict("Le rendez-vous n'a pas encore commencé.");
            }

            appointment.Status = AppointmentStatus.Completed;
            appointment.DecidedAtUtc = _clinic.UtcNow;
            Notify(appointment.Patient.UserId, NotificationType.AppointmentCompleted, "Rendez-vous terminé", "Votre rendez-vous a été marqué comme terminé.", appointment.Id);
            return Task.CompletedTask;
        }, cancellationToken);

    public Task<AppointmentDto> MarkNoShowAsync(int id, CancellationToken cancellationToken) =>
        ChangeAsync(id, (appointment, _) =>
        {
            EnsureDoctorOwns(appointment);
            if (appointment.Status != AppointmentStatus.Accepted)
            {
                throw AppException.Conflict("Seul un rendez-vous accepté peut être marqué comme absence.", ErrorCodes.InvalidStatus);
            }

            var threshold = appointment.StartsAtUtc.AddMinutes(_clinic.Settings.NoShowGraceMinutes);
            if (_clinic.UtcNow < threshold)
            {
                throw AppException.Conflict(
                    $"Le patient peut encore arriver. Le délai de grâce est de {_clinic.Settings.NoShowGraceMinutes} minutes.",
                    ErrorCodes.NoShowTooEarly);
            }

            appointment.Status = AppointmentStatus.NoShow;
            appointment.DecidedAtUtc = _clinic.UtcNow;
            Notify(appointment.Patient.UserId, NotificationType.AppointmentNoShow, "Absence enregistrée", "Le rendez-vous a été marqué comme absence du patient.", appointment.Id);
            return Task.CompletedTask;
        }, cancellationToken);

    private async Task<AppointmentDto> ChangeAsync(int id, Func<Appointment, CancellationToken, Task> change, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var appointment = await _db.Appointments
            .Include(item => item.Patient)
            .Include(item => item.Doctor)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (appointment is null || !CanAccess(appointment))
        {
            throw AppException.NotFound("Rendez-vous introuvable.");
        }

        await change(appointment, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    private IQueryable<Appointment> Restrict(IQueryable<Appointment> query)
    {
        var userId = _current.UserId;
        return _current.Role switch
        {
            UserRole.Patient => query.Where(appointment => appointment.Patient.UserId == userId),
            UserRole.Doctor => query.Where(appointment => appointment.Doctor.UserId == userId),
            UserRole.Admin => query,
            _ => query.Where(_ => false)
        };
    }

    private bool CanAccess(Appointment appointment) => _current.Role switch
    {
        UserRole.Admin => true,
        UserRole.Patient => appointment.Patient.UserId == _current.UserId,
        UserRole.Doctor => appointment.Doctor.UserId == _current.UserId,
        _ => false
    };

    private void EnsureDoctorOwns(Appointment appointment)
    {
        if (_current.Role != UserRole.Doctor || appointment.Doctor.UserId != _current.UserId)
        {
            throw AppException.NotFound("Rendez-vous introuvable.");
        }
    }

    private void EnsureCanCancel(Appointment appointment)
    {
        var allowed = _current.Role switch
        {
            UserRole.Admin => true,
            UserRole.Patient => appointment.Patient.UserId == _current.UserId,
            UserRole.Doctor => appointment.Doctor.UserId == _current.UserId,
            _ => false
        };
        if (!allowed)
        {
            throw AppException.NotFound("Rendez-vous introuvable.");
        }
    }

    private void Notify(int userId, NotificationType type, string title, string body, int appointmentId) =>
        _db.Notifications.Add(Notification(userId, type, title, body, appointmentId));

    private AppNotification Notification(int userId, NotificationType type, string title, string body, int? appointmentId) => new()
    {
        UserId = userId,
        Type = type,
        Title = title,
        Body = body,
        CreatedAtUtc = _clinic.UtcNow,
        AppointmentId = appointmentId
    };

    private System.Linq.Expressions.Expression<Func<Appointment, AppointmentDto>> Project() => appointment => new AppointmentDto
    {
        Id = appointment.Id,
        Status = appointment.Status,
        StartsAtUtc = appointment.StartsAtUtc,
        EndsAtUtc = appointment.EndsAtUtc,
        ClinicDate = appointment.ClinicDate,
        DoctorId = appointment.DoctorId,
        DoctorName = appointment.Doctor.User.FirstName + " " + appointment.Doctor.User.LastName,
        SpecialtyName = appointment.Doctor.Specialty.Name,
        PatientId = appointment.PatientId,
        PatientName = appointment.Patient.User.FirstName + " " + appointment.Patient.User.LastName,
        Reason = appointment.Reason,
        DecisionNote = appointment.DecisionNote,
        CreatedAtUtc = appointment.CreatedAtUtc
    };

    private void Stamp(IEnumerable<AppointmentDto> rows)
    {
        foreach (var row in rows)
        {
            row.TimeZone = _clinic.TimeZoneId;
            row.StartsAtUtc = DateTime.SpecifyKind(row.StartsAtUtc, DateTimeKind.Utc);
            row.EndsAtUtc = DateTime.SpecifyKind(row.EndsAtUtc, DateTimeKind.Utc);
            row.CreatedAtUtc = DateTime.SpecifyKind(row.CreatedAtUtc, DateTimeKind.Utc);
        }
    }

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
