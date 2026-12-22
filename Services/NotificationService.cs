using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;
using SmartCare.API.Models;

namespace SmartCare.API.Services;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> ListAsync(bool unreadOnly, CancellationToken cancellationToken);
    Task MarkReadAsync(int id, CancellationToken cancellationToken);
    Task MarkAllReadAsync(CancellationToken cancellationToken);
}

public sealed class NotificationService : INotificationService
{
    private readonly SmartCareDbContext _db;
    private readonly ICurrentUserService _current;

    public NotificationService(SmartCareDbContext db, ICurrentUserService current)
    {
        _db = db;
        _current = current;
    }

    public async Task<IReadOnlyList<NotificationDto>> ListAsync(bool unreadOnly, CancellationToken cancellationToken)
    {
        var query = _db.Notifications.AsNoTracking().Where(item => item.UserId == _current.UserId);
        if (unreadOnly)
        {
            query = query.Where(item => !item.IsRead);
        }

        return await query.OrderByDescending(item => item.CreatedAtUtc)
            .Take(100)
            .Select(item => new NotificationDto(item.Id, item.Type, item.Title, item.Body, item.IsRead, item.CreatedAtUtc, item.AppointmentId))
            .ToListAsync(cancellationToken);
    }

    public async Task MarkReadAsync(int id, CancellationToken cancellationToken)
    {
        var notification = await _db.Notifications.FirstOrDefaultAsync(item => item.Id == id && item.UserId == _current.UserId, cancellationToken)
                           ?? throw AppException.NotFound("Notification introuvable.");
        notification.IsRead = true;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllReadAsync(CancellationToken cancellationToken)
    {
        await _db.Notifications
            .Where(item => item.UserId == _current.UserId && !item.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.IsRead, true), cancellationToken);
    }
}

public sealed class AppointmentReminderWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<AppointmentReminderWorker> _logger;

    public AppointmentReminderWorker(IServiceScopeFactory scopes, ILogger<AppointmentReminderWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CreateRemindersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "La création des rappels de rendez-vous a échoué.");
            }

            await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
        }
    }

    private async Task CreateRemindersAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Data.SmartCareDbContext>();
        var clinic = scope.ServiceProvider.GetRequiredService<ClinicTime>();
        var now = clinic.UtcNow;
        var until = now.AddHours(clinic.Settings.ReminderLeadHours);
        var due = await db.Appointments
            .Include(appointment => appointment.Patient)
            .Include(appointment => appointment.Doctor).ThenInclude(doctor => doctor.User)
            .Where(appointment => appointment.Status == Models.AppointmentStatus.Accepted
                                  && appointment.StartsAtUtc > now
                                  && appointment.StartsAtUtc <= until
                                  && !db.Notifications.Any(notification => notification.AppointmentId == appointment.Id && notification.IsReminder))
            .ToListAsync(cancellationToken);

        if (due.Count == 0)
        {
            return;
        }

        foreach (var appointment in due)
        {
            var when = clinic.ToClinic(appointment.StartsAtUtc).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            db.Notifications.Add(new Models.AppNotification
            {
                UserId = appointment.Patient.UserId,
                Type = Models.NotificationType.AppointmentReminder,
                Title = "Rappel de rendez-vous",
                Body = $"Rendez-vous le {when} avec {appointment.Doctor.User.FirstName} {appointment.Doctor.User.LastName}.",
                CreatedAtUtc = now,
                AppointmentId = appointment.Id,
                IsReminder = true
            });
            db.Notifications.Add(new Models.AppNotification
            {
                UserId = appointment.Doctor.UserId,
                Type = Models.NotificationType.AppointmentReminder,
                Title = "Rappel de rendez-vous",
                Body = $"Rendez-vous le {when} avec {appointment.Patient.User.FirstName} {appointment.Patient.User.LastName}.",
                CreatedAtUtc = now,
                AppointmentId = appointment.Id,
                IsReminder = true
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("{Count} rappel(s) de rendez-vous créé(s).", due.Count);
    }
}
