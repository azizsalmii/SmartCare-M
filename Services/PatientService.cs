using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;
using SmartCare.API.Models;

namespace SmartCare.API.Services;

public interface IPatientService
{
    Task<PagedResult<UserProfileDto>> ListAsync(string? name, int page, int pageSize, CancellationToken cancellationToken);
}

public sealed class PatientService : IPatientService
{
    private readonly SmartCareDbContext _db;
    private readonly ProfileMapper _profiles;

    public PatientService(SmartCareDbContext db, ProfileMapper profiles)
    {
        _db = db;
        _profiles = profiles;
    }

    public async Task<PagedResult<UserProfileDto>> ListAsync(string? name, int page, int pageSize, CancellationToken cancellationToken)
    {
        var (currentPage, size) = Paging.Normalize(page, pageSize);
        var query = _db.Users.AsNoTracking().Include(user => user.Patient).Where(user => user.Role == UserRole.Patient);
        if (!string.IsNullOrWhiteSpace(name))
        {
            var term = name.Trim().Replace("%", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal);
            if (term.Length > 0)
            {
                query = query.Where(user => user.FirstName.Contains(term) || user.LastName.Contains(term) || user.Email.Contains(term));
            }
        }

        var total = await query.CountAsync(cancellationToken);
        var users = await query.OrderBy(user => user.LastName).Skip((currentPage - 1) * size).Take(size).ToListAsync(cancellationToken);
        return new PagedResult<UserProfileDto>(users.Select(_profiles.Map).ToList(), currentPage, size, total);
    }
}
