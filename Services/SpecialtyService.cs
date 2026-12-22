using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;
using SmartCare.API.Models;

namespace SmartCare.API.Services;

public interface ISpecialtyService
{
    Task<IReadOnlyList<SpecialtyDto>> ListAsync(bool activeOnly, CancellationToken cancellationToken);
    Task<SpecialtyDto> CreateAsync(SpecialtyRequest request, CancellationToken cancellationToken);
    Task<SpecialtyDto> UpdateAsync(int id, SpecialtyRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(int id, CancellationToken cancellationToken);
}

public sealed class SpecialtyService : ISpecialtyService
{
    private readonly SmartCareDbContext _db;

    public SpecialtyService(SmartCareDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<SpecialtyDto>> ListAsync(bool activeOnly, CancellationToken cancellationToken)
    {
        var query = _db.Specialties.AsNoTracking();
        if (activeOnly)
        {
            query = query.Where(specialty => specialty.IsActive);
        }

        return await query.OrderBy(specialty => specialty.Name)
            .Select(specialty => new SpecialtyDto(specialty.Id, specialty.Name, specialty.Description, specialty.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<SpecialtyDto> CreateAsync(SpecialtyRequest request, CancellationToken cancellationToken)
    {
        var specialty = new Specialty
        {
            Name = request.Name.Trim(),
            Description = Clean(request.Description),
            IsActive = request.IsActive
        };
        _db.Specialties.Add(specialty);
        await SaveAsync(cancellationToken);
        return new SpecialtyDto(specialty.Id, specialty.Name, specialty.Description, specialty.IsActive);
    }

    public async Task<SpecialtyDto> UpdateAsync(int id, SpecialtyRequest request, CancellationToken cancellationToken)
    {
        var specialty = await _db.Specialties.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                        ?? throw AppException.NotFound("Spécialité introuvable.");
        specialty.Name = request.Name.Trim();
        specialty.Description = Clean(request.Description);
        specialty.IsActive = request.IsActive;
        await SaveAsync(cancellationToken);
        return new SpecialtyDto(specialty.Id, specialty.Name, specialty.Description, specialty.IsActive);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var specialty = await _db.Specialties.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                        ?? throw AppException.NotFound("Spécialité introuvable.");
        if (await _db.Doctors.AnyAsync(doctor => doctor.SpecialtyId == id, cancellationToken))
        {
            throw AppException.Conflict("Cette spécialité est utilisée par au moins un médecin.");
        }

        _db.Specialties.Remove(specialty);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (DbErrors.IsUniqueViolation(exception))
        {
            throw AppException.Conflict("Une spécialité porte déjà ce nom.");
        }
    }

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
