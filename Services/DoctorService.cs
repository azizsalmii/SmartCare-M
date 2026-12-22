using Microsoft.AspNetCore.Identity;
using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;
using SmartCare.API.Models;

namespace SmartCare.API.Services;

public interface IDoctorService
{
    Task<PagedResult<DoctorCardDto>> SearchAsync(string? name, int? specialtyId, int page, int pageSize, CancellationToken cancellationToken);
    Task<DoctorCardDto> GetPublicAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<SlotDto>> GetSlotsAsync(int id, DateOnly date, CancellationToken cancellationToken);
    Task<DoctorAdminDto> CreateAsync(AdminCreateDoctorRequest request, CancellationToken cancellationToken);
    Task<PagedResult<DoctorAdminDto>> AdminListAsync(string? name, int? specialtyId, int page, int pageSize, CancellationToken cancellationToken);
    Task<DoctorAdminDto> AdminUpdateAsync(int id, AdminUpdateDoctorRequest request, CancellationToken cancellationToken);
}

public sealed class DoctorService : IDoctorService
{
    private readonly SmartCareDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IClock _clock;
    private readonly ClinicTime _clinic;
    private readonly ScheduleGuard _schedule;

    public DoctorService(SmartCareDbContext db, IPasswordHasher<User> hasher, IClock clock, ClinicTime clinic, ScheduleGuard schedule)
    {
        _db = db;
        _hasher = hasher;
        _clock = clock;
        _clinic = clinic;
        _schedule = schedule;
    }

    public async Task<PagedResult<DoctorCardDto>> SearchAsync(string? name, int? specialtyId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var (currentPage, size) = Paging.Normalize(page, pageSize);
        var query = PublicQuery();
        if (specialtyId is int specialty)
        {
            query = query.Where(doctor => doctor.SpecialtyId == specialty);
        }

        query = ApplyName(query, name);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(doctor => doctor.User.LastName).ThenBy(doctor => doctor.User.FirstName)
            .Skip((currentPage - 1) * size)
            .Take(size)
            .Select(doctor => new DoctorCardDto(
                doctor.Id,
                doctor.User.FirstName,
                doctor.User.LastName,
                doctor.SpecialtyId,
                doctor.Specialty.Name,
                doctor.Bio,
                doctor.ConsultationDurationMinutes))
            .ToListAsync(cancellationToken);
        return new PagedResult<DoctorCardDto>(items, currentPage, size, total);
    }

    public async Task<DoctorCardDto> GetPublicAsync(int id, CancellationToken cancellationToken)
    {
        var doctor = await PublicQuery()
            .Where(item => item.Id == id)
            .Select(item => new DoctorCardDto(item.Id, item.User.FirstName, item.User.LastName, item.SpecialtyId, item.Specialty.Name, item.Bio, item.ConsultationDurationMinutes))
            .FirstOrDefaultAsync(cancellationToken);
        return doctor ?? throw AppException.NotFound("Médecin introuvable.");
    }

    public async Task<IReadOnlyList<SlotDto>> GetSlotsAsync(int id, DateOnly date, CancellationToken cancellationToken)
    {
        var today = _clinic.ClinicDate(_clinic.UtcNow);
        if (date < today)
        {
            return [];
        }

        if (date > today.AddDays(_clinic.Settings.BookingHorizonDays))
        {
            throw AppException.Validation($"Les créneaux ne peuvent pas être consultés au-delà de {_clinic.Settings.BookingHorizonDays} jours.");
        }

        var doctor = await _schedule.RequireBookableDoctorAsync(id, cancellationToken);
        var slots = await _schedule.AvailableSlotsAsync(doctor, date, _clinic.UtcNow, null, cancellationToken);
        return slots.Select(slot => new SlotDto(slot.StartUtc, slot.EndUtc, date, _clinic.TimeZoneId)).ToList();
    }

    public async Task<DoctorAdminDto> CreateAsync(AdminCreateDoctorRequest request, CancellationToken cancellationToken)
    {
        PasswordRules.EnsureValid(request.Password);
        if (request.ConsultationDurationMinutes % 5 != 0)
        {
            throw AppException.Validation("La durée de consultation doit être un multiple de 5 minutes.");
        }

        var specialty = await _db.Specialties.FirstOrDefaultAsync(item => item.Id == request.SpecialtyId && item.IsActive, cancellationToken)
                        ?? throw AppException.Validation("La spécialité est introuvable ou inactive.");
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            throw AppException.Conflict("Un compte existe déjà avec cet e-mail.");
        }

        var user = new User
        {
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Phone = Clean(request.Phone),
            Role = UserRole.Doctor,
            IsActive = true,
            CreatedAtUtc = _clock.UtcNow,
            Doctor = new Doctor
            {
                SpecialtyId = specialty.Id,
                LicenseNumber = Clean(request.LicenseNumber),
                Bio = Clean(request.Bio),
                ConsultationDurationMinutes = request.ConsultationDurationMinutes
            }
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);
        _db.Users.Add(user);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (DbErrors.IsUniqueViolation(exception))
        {
            throw AppException.Conflict("Un compte existe déjà avec cet e-mail.");
        }

        return ToAdmin(user.Doctor!, user, specialty.Name);
    }

    public async Task<PagedResult<DoctorAdminDto>> AdminListAsync(string? name, int? specialtyId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var (currentPage, size) = Paging.Normalize(page, pageSize);
        var query = _db.Doctors.AsNoTracking().Include(doctor => doctor.User).Include(doctor => doctor.Specialty).AsQueryable();
        if (specialtyId is int specialty)
        {
            query = query.Where(doctor => doctor.SpecialtyId == specialty);
        }

        query = ApplyName(query, name);
        var total = await query.CountAsync(cancellationToken);
        var doctors = await query.OrderBy(doctor => doctor.User.LastName)
            .Skip((currentPage - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);
        return new PagedResult<DoctorAdminDto>(doctors.Select(doctor => ToAdmin(doctor, doctor.User, doctor.Specialty.Name)).ToList(), currentPage, size, total);
    }

    public async Task<DoctorAdminDto> AdminUpdateAsync(int id, AdminUpdateDoctorRequest request, CancellationToken cancellationToken)
    {
        if (request.ConsultationDurationMinutes % 5 != 0)
        {
            throw AppException.Validation("La durée de consultation doit être un multiple de 5 minutes.");
        }

        var doctor = await _db.Doctors
            .Include(item => item.User)
            .Include(item => item.Specialty)
            .Include(item => item.Availabilities)
            .Include(item => item.Absences)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw AppException.NotFound("Médecin introuvable.");

        var specialty = await _db.Specialties.FirstOrDefaultAsync(item => item.Id == request.SpecialtyId && item.IsActive, cancellationToken)
                        ?? throw AppException.Validation("La spécialité est introuvable ou inactive.");

        if (request.ConsultationDurationMinutes != doctor.ConsultationDurationMinutes)
        {
            await _schedule.EnsureFutureAppointmentsFitAsync(doctor, request.ConsultationDurationMinutes, ScheduleGuard.ToWindows(doctor.Availabilities), cancellationToken);
        }

        doctor.SpecialtyId = specialty.Id;
        doctor.LicenseNumber = Clean(request.LicenseNumber);
        doctor.Bio = Clean(request.Bio);
        doctor.ConsultationDurationMinutes = request.ConsultationDurationMinutes;
        await _db.SaveChangesAsync(cancellationToken);
        doctor.Specialty = specialty;
        return ToAdmin(doctor, doctor.User, specialty.Name);
    }

    private IQueryable<Doctor> PublicQuery() => _db.Doctors.AsNoTracking()
        .Where(doctor => doctor.User.IsActive && doctor.Specialty.IsActive);

    private static IQueryable<Doctor> ApplyName(IQueryable<Doctor> query, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return query;
        }

        var term = name.Trim().Replace("%", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal);
        if (term.Length == 0)
        {
            return query;
        }

        return query.Where(doctor => doctor.User.FirstName.Contains(term) || doctor.User.LastName.Contains(term));
    }

    private static DoctorAdminDto ToAdmin(Doctor doctor, User user, string specialtyName) => new()
    {
        Id = doctor.Id,
        UserId = user.Id,
        Email = user.Email,
        FirstName = user.FirstName,
        LastName = user.LastName,
        Phone = user.Phone,
        IsActive = user.IsActive,
        SpecialtyId = doctor.SpecialtyId,
        SpecialtyName = specialtyName,
        LicenseNumber = doctor.LicenseNumber,
        Bio = doctor.Bio,
        ConsultationDurationMinutes = doctor.ConsultationDurationMinutes
    };

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
