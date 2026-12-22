using Microsoft.AspNetCore.Identity;
using SmartCare.API.Models;
using SmartCare.API.Services;

namespace SmartCare.API.Data;

/// <summary>
/// Comptes locaux pour découvrir l'application. Uniquement sur SQL Server,
/// jamais sur la base SQLite des tests. Les comptes déjà présents sont conservés.
/// </summary>
public static class DemoClinicSeeder
{
    public const string AdminPassword = "Admin#2026";
    public const string DoctorPassword = "Doctor#2026";
    public const string PatientPassword = "Patient#2026";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartCareDbContext>();
        if (!db.Database.IsSqlServer())
        {
            return;
        }

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var clinic = scope.ServiceProvider.GetRequiredService<ClinicTime>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoClinicSeeder");
        var now = DateTime.SpecifyKind(clock.UtcNow, DateTimeKind.Utc);

        await EnsureAdminAsync(db, hasher, now);
        var cardio = await EnsureSpecialtyAsync(db, "Cardiologie", "Suivi du cœur, de la tension et des bilans cardiovasculaires.");
        var dermato = await EnsureSpecialtyAsync(db, "Dermatologie", "Peau, grains de beauté et affections dermatologiques.");
        var generale = await EnsureSpecialtyAsync(db, "Médecine générale", "Consultations de suivi et premiers recours.");
        var pediatrie = await EnsureSpecialtyAsync(db, "Pédiatrie", "Suivi des nourrissons, enfants et adolescents.");

        var amira = await EnsureDoctorAsync(db, hasher, now, "amira.mansouri@smartcare.local", "Amira", "Mansouri", "+216 98 120 441", cardio, "TN-CARD-1044", "Cardiologue, ancienne interne de La Rabta. Consultations de contrôle et bilans de tension.");
        var youssef = await EnsureDoctorAsync(db, hasher, now, "youssef.gharbi@smartcare.local", "Youssef", "Gharbi", "+216 55 440 218", dermato, "TN-DERM-2281", "Dermatologue. Dépistage, acné et suivi des lésions cutanées.");
        var sarah = await EnsureDoctorAsync(db, hasher, now, "sarah.mejri@smartcare.local", "Sarah", "Mejri", "+216 22 901 774", generale, "TN-MG-3310", "Médecin généraliste. Consultations de suivi, certificats et orientation.");
        var nadia = await EnsureDoctorAsync(db, hasher, now, "nadia.cherif@smartcare.local", "Nadia", "Cherif", "+216 29 615 083", pediatrie, "TN-PED-1175", "Pédiatre. Suivi de croissance, vaccins et consultations aiguës.");

        foreach (var doctor in new[] { amira, youssef, sarah, nadia })
        {
            await EnsureWeekAsync(db, doctor.Id);
        }

        var nextWeek = clinic.ClinicDate(now).AddDays(7);
        await EnsureAbsenceAsync(db, nadia.Id, nextWeek, nextWeek.AddDays(2), "Congrès de pédiatrie");

        var leila = await EnsurePatientAsync(db, hasher, now, "leila.benali@smartcare.local", "Leïla", "Benali", "+216 20 448 915", new DateOnly(1992, 4, 18));
        var karim = await EnsurePatientAsync(db, hasher, now, "karim.trabelsi@smartcare.local", "Karim", "Trabelsi", "+216 23 770 164", new DateOnly(1986, 11, 2));
        await EnsurePatientAsync(db, hasher, now, "ines.hamdi@smartcare.local", "Inès", "Hamdi", "+216 50 228 640", new DateOnly(1998, 7, 9));

        var upcoming = NextOpenDay(clinic, now, 1);
        var previous = PreviousOpenDay(clinic, now);
        await EnsureAppointmentAsync(db, clinic, now, leila, amira, upcoming, new TimeOnly(9, 0), AppointmentStatus.Pending, "Contrôle de tension", leila.UserId, amira.UserId, "Nouvelle demande", "Leïla Benali souhaite un contrôle de tension.");
        await EnsureAppointmentAsync(db, clinic, now, karim, youssef, upcoming, new TimeOnly(11, 0), AppointmentStatus.Accepted, "Contrôle d'un grain de beauté", karim.UserId, youssef.UserId, "Rendez-vous accepté", "Votre consultation de dermatologie est confirmée.");
        await EnsureAppointmentAsync(db, clinic, now, karim, sarah, previous, new TimeOnly(15, 0), AppointmentStatus.Completed, "Bilan annuel", null, null, null, null);

        logger.LogInformation("Clinique de démonstration prête. Patients, médecins et rendez-vous vérifiés.");
    }

    private static async Task EnsureAdminAsync(SmartCareDbContext db, IPasswordHasher<User> hasher, DateTime now)
    {
        if (await db.Users.AnyAsync(user => user.Email == "admin@smartcare.local"))
        {
            return;
        }

        var user = new User
        {
            Email = "admin@smartcare.local",
            FirstName = "Inès",
            LastName = "Khelifi",
            Phone = "+216 71 000 240",
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAtUtc = now
        };
        user.PasswordHash = hasher.HashPassword(user, AdminPassword);
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }

    private static async Task<int> EnsureSpecialtyAsync(SmartCareDbContext db, string name, string description)
    {
        var existing = await db.Specialties.FirstOrDefaultAsync(item => item.Name == name);
        if (existing != null)
        {
            return existing.Id;
        }

        var specialty = new Specialty { Name = name, Description = description, IsActive = true };
        db.Specialties.Add(specialty);
        await db.SaveChangesAsync();
        return specialty.Id;
    }

    private static async Task<(int Id, int UserId)> EnsureDoctorAsync(
        SmartCareDbContext db,
        IPasswordHasher<User> hasher,
        DateTime now,
        string email,
        string firstName,
        string lastName,
        string phone,
        int specialtyId,
        string license,
        string bio)
    {
        var existing = await db.Users.Include(user => user.Doctor).FirstOrDefaultAsync(user => user.Email == email);
        if (existing?.Doctor != null)
        {
            return (existing.Doctor.Id, existing.Id);
        }

        var user = new User
        {
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            Phone = phone,
            Role = UserRole.Doctor,
            IsActive = true,
            CreatedAtUtc = now,
            Doctor = new Doctor
            {
                SpecialtyId = specialtyId,
                LicenseNumber = license,
                Bio = bio,
                ConsultationDurationMinutes = 30
            }
        };
        user.PasswordHash = hasher.HashPassword(user, DoctorPassword);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return (user.Doctor!.Id, user.Id);
    }

    private static async Task<(int Id, int UserId)> EnsurePatientAsync(
        SmartCareDbContext db,
        IPasswordHasher<User> hasher,
        DateTime now,
        string email,
        string firstName,
        string lastName,
        string phone,
        DateOnly birth)
    {
        var existing = await db.Users.Include(user => user.Patient).FirstOrDefaultAsync(user => user.Email == email);
        if (existing?.Patient != null)
        {
            return (existing.Patient.Id, existing.Id);
        }

        var user = new User
        {
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            Phone = phone,
            Role = UserRole.Patient,
            IsActive = true,
            CreatedAtUtc = now,
            Patient = new Patient { DateOfBirth = birth }
        };
        user.PasswordHash = hasher.HashPassword(user, PatientPassword);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return (user.Patient!.Id, user.Id);
    }

    private static async Task EnsureWeekAsync(SmartCareDbContext db, int doctorId)
    {
        if (await db.DoctorAvailabilities.AnyAsync(item => item.DoctorId == doctorId))
        {
            return;
        }

        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            db.DoctorAvailabilities.Add(new DoctorAvailability { DoctorId = doctorId, DayOfWeek = day, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(12, 0) });
            db.DoctorAvailabilities.Add(new DoctorAvailability { DoctorId = doctorId, DayOfWeek = day, StartTime = new TimeOnly(14, 0), EndTime = new TimeOnly(17, 0) });
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureAbsenceAsync(SmartCareDbContext db, int doctorId, DateOnly start, DateOnly end, string reason)
    {
        var exists = await db.DoctorAbsences.AnyAsync(item => item.DoctorId == doctorId && item.StartsOn == start);
        if (exists)
        {
            return;
        }

        db.DoctorAbsences.Add(new DoctorAbsence { DoctorId = doctorId, StartsOn = start, EndsOn = end, Reason = reason });
        await db.SaveChangesAsync();
    }

    private static async Task EnsureAppointmentAsync(
        SmartCareDbContext db,
        ClinicTime clinic,
        DateTime now,
        (int Id, int UserId) patient,
        (int Id, int UserId) doctor,
        DateOnly clinicDate,
        TimeOnly time,
        AppointmentStatus status,
        string reason,
        int? notifyPatient,
        int? notifyDoctor,
        string? title,
        string? body)
    {
        var starts = DateTime.SpecifyKind(clinic.ToUtc(clinicDate, time), DateTimeKind.Utc);
        var exists = await db.Appointments.AnyAsync(item => item.PatientId == patient.Id && item.DoctorId == doctor.Id && item.StartsAtUtc == starts);
        if (exists)
        {
            return;
        }

        var appointment = new Appointment
        {
            PatientId = patient.Id,
            DoctorId = doctor.Id,
            StartsAtUtc = starts,
            EndsAtUtc = starts.AddMinutes(30),
            ClinicDate = clinicDate,
            Status = status,
            Reason = reason,
            CreatedAtUtc = now,
            DecidedAtUtc = status == AppointmentStatus.Pending ? null : now
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();

        if (notifyPatient != null && title != null && body != null)
        {
            db.Notifications.Add(new AppNotification
            {
                UserId = notifyPatient.Value,
                Type = status == AppointmentStatus.Accepted ? NotificationType.AppointmentAccepted : NotificationType.AppointmentRequested,
                Title = title,
                Body = body,
                CreatedAtUtc = now,
                AppointmentId = appointment.Id
            });
        }

        if (notifyDoctor != null && status == AppointmentStatus.Pending)
        {
            db.Notifications.Add(new AppNotification
            {
                UserId = notifyDoctor.Value,
                Type = NotificationType.AppointmentRequested,
                Title = "Demande à traiter",
                Body = body ?? "Une nouvelle demande de rendez-vous est arrivée.",
                CreatedAtUtc = now,
                AppointmentId = appointment.Id
            });
        }

        await db.SaveChangesAsync();
    }

    private static DateOnly NextOpenDay(ClinicTime clinic, DateTime utcNow, int businessDays)
    {
        var day = clinic.ClinicDate(utcNow);
        var moved = 0;
        while (moved < businessDays)
        {
            day = day.AddDays(1);
            if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            {
                moved++;
            }
        }

        return day;
    }

    private static DateOnly PreviousOpenDay(ClinicTime clinic, DateTime utcNow)
    {
        var day = clinic.ClinicDate(utcNow);
        do
        {
            day = day.AddDays(-1);
        }
        while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);

        return day;
    }
}
