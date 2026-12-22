using SmartCare.API.Models;

namespace SmartCare.API.Data;

public class SmartCareDbContext : DbContext
{
    public SmartCareDbContext(DbContextOptions<SmartCareDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<DoctorAvailability> DoctorAvailabilities => Set<DoctorAvailability>();
    public DbSet<DoctorAbsence> DoctorAbsences => Set<DoctorAbsence>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<AppNotification> Notifications => Set<AppNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(user => user.Email).HasMaxLength(256).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(user => user.FirstName).HasMaxLength(80).IsRequired();
            entity.Property(user => user.LastName).HasMaxLength(80).IsRequired();
            entity.Property(user => user.Phone).HasMaxLength(30);
            entity.HasIndex(user => user.Email).IsUnique();
            entity.HasOne(user => user.Patient).WithOne(patient => patient.User).HasForeignKey<Patient>(patient => patient.UserId);
            entity.HasOne(user => user.Doctor).WithOne(doctor => doctor.User).HasForeignKey<Doctor>(doctor => doctor.UserId);
        });

        modelBuilder.Entity<Specialty>(entity =>
        {
            entity.Property(specialty => specialty.Name).HasMaxLength(120).IsRequired();
            entity.Property(specialty => specialty.Description).HasMaxLength(500);
            entity.HasIndex(specialty => specialty.Name).IsUnique();
        });

        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.Property(doctor => doctor.LicenseNumber).HasMaxLength(40);
            entity.Property(doctor => doctor.Bio).HasMaxLength(1000);
            entity.HasIndex(doctor => doctor.UserId).IsUnique();
        });

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasIndex(patient => patient.UserId).IsUnique();
        });

        modelBuilder.Entity<DoctorAvailability>(entity =>
        {
            entity.HasIndex(window => new { window.DoctorId, window.DayOfWeek, window.StartTime });
        });

        modelBuilder.Entity<DoctorAbsence>(entity =>
        {
            entity.Property(absence => absence.Reason).HasMaxLength(300);
            entity.HasIndex(absence => new { absence.DoctorId, absence.StartsOn, absence.EndsOn });
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.Property(appointment => appointment.Reason).HasMaxLength(500);
            entity.Property(appointment => appointment.DecisionNote).HasMaxLength(500);
            entity.Property(appointment => appointment.DoctorSlotKey).HasMaxLength(80);
            entity.Property(appointment => appointment.PatientSlotKey).HasMaxLength(80);
            entity.HasIndex(appointment => appointment.DoctorSlotKey).IsUnique();
            entity.HasIndex(appointment => appointment.PatientSlotKey).IsUnique();
            entity.HasIndex(appointment => new { appointment.DoctorId, appointment.StartsAtUtc });
            entity.HasIndex(appointment => new { appointment.PatientId, appointment.StartsAtUtc });
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.Property(token => token.TokenHash).HasMaxLength(128).IsRequired();
            entity.Property(token => token.CreatedByIp).HasMaxLength(64);
            entity.Property(token => token.ReplacedByTokenHash).HasMaxLength(128);
            entity.HasIndex(token => token.TokenHash).IsUnique();
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.Property(token => token.TokenHash).HasMaxLength(128).IsRequired();
            entity.HasIndex(token => token.TokenHash).IsUnique();
        });

        modelBuilder.Entity<AppNotification>(entity =>
        {
            entity.Property(notification => notification.Title).HasMaxLength(120).IsRequired();
            entity.Property(notification => notification.Body).HasMaxLength(500).IsRequired();
            entity.HasIndex(notification => new { notification.UserId, notification.IsRead, notification.CreatedAtUtc });
            entity.HasIndex(notification => new { notification.AppointmentId, notification.IsReminder });
        });
    }

    public override int SaveChanges()
    {
        SyncAppointmentKeys();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SyncAppointmentKeys();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void SyncAppointmentKeys()
    {
        foreach (var entry in ChangeTracker.Entries<Appointment>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            var appointment = entry.Entity;
            var active = appointment.Status is AppointmentStatus.Pending or AppointmentStatus.Accepted;
            var stamp = DateTime.SpecifyKind(appointment.StartsAtUtc, DateTimeKind.Utc)
                .ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture);
            appointment.DoctorSlotKey = active ? $"d{appointment.DoctorId}-{stamp}" : null;
            appointment.PatientSlotKey = active ? $"p{appointment.PatientId}-{stamp}" : null;
        }
    }
}
