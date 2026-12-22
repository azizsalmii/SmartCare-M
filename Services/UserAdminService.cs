using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;
using SmartCare.API.Models;

namespace SmartCare.API.Services;

public interface IUserAdminService
{
    Task<PagedResult<UserProfileDto>> ListAsync(UserRole? role, string? search, int page, int pageSize, CancellationToken cancellationToken);
    Task SetActiveAsync(int userId, bool isActive, CancellationToken cancellationToken);
    Task<UserProfileDto> UpdateAsync(int userId, AdminUpdateUserRequest request, CancellationToken cancellationToken);
}

public sealed class UserAdminService : IUserAdminService
{
    private readonly SmartCareDbContext _db;
    private readonly ICurrentUserService _current;
    private readonly ProfileMapper _profiles;

    public UserAdminService(SmartCareDbContext db, ICurrentUserService current, ProfileMapper profiles)
    {
        _db = db;
        _current = current;
        _profiles = profiles;
    }

    public async Task<PagedResult<UserProfileDto>> ListAsync(UserRole? role, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        var (currentPage, size) = Paging.Normalize(page, pageSize);
        var query = _db.Users.AsNoTracking().Include(user => user.Patient).Include(user => user.Doctor).ThenInclude(doctor => doctor!.Specialty).AsQueryable();
        if (role is UserRole filtered)
        {
            query = query.Where(user => user.Role == filtered);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().Replace("%", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal);
            if (term.Length > 0)
            {
                query = query.Where(user => user.FirstName.Contains(term) || user.LastName.Contains(term) || user.Email.Contains(term));
            }
        }

        var total = await query.CountAsync(cancellationToken);
        var users = await query.OrderBy(user => user.LastName).Skip((currentPage - 1) * size).Take(size).ToListAsync(cancellationToken);
        return new PagedResult<UserProfileDto>(users.Select(_profiles.Map).ToList(), currentPage, size, total);
    }

    public async Task SetActiveAsync(int userId, bool isActive, CancellationToken cancellationToken)
    {
        if (userId == _current.UserId && !isActive)
        {
            throw AppException.Conflict("Vous ne pouvez pas désactiver votre propre compte.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(item => item.Id == userId, cancellationToken)
                   ?? throw AppException.NotFound("Utilisateur introuvable.");
        user.IsActive = isActive;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserProfileDto> UpdateAsync(int userId, AdminUpdateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.Include(item => item.Patient).Include(item => item.Doctor).ThenInclude(doctor => doctor!.Specialty)
            .FirstOrDefaultAsync(item => item.Id == userId, cancellationToken)
            ?? throw AppException.NotFound("Utilisateur introuvable.");
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        await _db.SaveChangesAsync(cancellationToken);
        return _profiles.Map(user);
    }
}
