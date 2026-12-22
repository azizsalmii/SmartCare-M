using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Models;

namespace SmartCare.API.Services;

public interface IStatsService
{
    Task<StatsDto> GetAsync(CancellationToken cancellationToken);
}

public sealed class StatsService : IStatsService
{
    private readonly SmartCareDbContext _db;
    private readonly ClinicTime _clinic;

    public StatsService(SmartCareDbContext db, ClinicTime clinic)
    {
        _db = db;
        _clinic = clinic;
    }

    public async Task<StatsDto> GetAsync(CancellationToken cancellationToken)
    {
        var now = _clinic.UtcNow;
        return new StatsDto(
            await _db.Users.CountAsync(user => user.Role == UserRole.Patient, cancellationToken),
            await _db.Users.CountAsync(user => user.Role == UserRole.Doctor, cancellationToken),
            await _db.Specialties.CountAsync(specialty => specialty.IsActive, cancellationToken),
            await _db.Appointments.CountAsync(appointment => appointment.Status == AppointmentStatus.Pending, cancellationToken),
            await _db.Appointments.CountAsync(appointment => appointment.Status == AppointmentStatus.Accepted, cancellationToken),
            await _db.Appointments.CountAsync(appointment => appointment.Status == AppointmentStatus.Completed, cancellationToken),
            await _db.Appointments.CountAsync(appointment => appointment.Status == AppointmentStatus.Cancelled, cancellationToken),
            await _db.Appointments.CountAsync(appointment =>
                appointment.StartsAtUtc >= now
                && (appointment.Status == AppointmentStatus.Pending || appointment.Status == AppointmentStatus.Accepted), cancellationToken));
    }
}
