using Microsoft.AspNetCore.Identity;
using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;
using SmartCare.API.Models;

namespace SmartCare.API.Services;

public interface IAccountService
{
    Task<UserProfileDto> GetMineAsync(CancellationToken cancellationToken);
    Task<UserProfileDto> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken);
}

public sealed class AccountService : IAccountService
{
    private readonly SmartCareDbContext _db;
    private readonly ICurrentUserService _current;
    private readonly IPasswordHasher<User> _hasher;
    private readonly ITokenService _tokens;
    private readonly ClinicTime _clinic;
    private readonly ProfileMapper _profiles;

    public AccountService(
        SmartCareDbContext db,
        ICurrentUserService current,
        IPasswordHasher<User> hasher,
        ITokenService tokens,
        ClinicTime clinic,
        ProfileMapper profiles)
    {
        _db = db;
        _current = current;
        _hasher = hasher;
        _tokens = tokens;
        _clinic = clinic;
        _profiles = profiles;
    }

    public async Task<UserProfileDto> GetMineAsync(CancellationToken cancellationToken)
    {
        var user = await LoadAsync(cancellationToken);
        return _profiles.Map(user);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var user = await LoadAsync(cancellationToken);
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();

        if (user.Patient is not null)
        {
            if (request.DateOfBirth is DateOnly birth)
            {
                var today = _clinic.ClinicDate(_clinic.UtcNow);
                if (birth > today || birth < today.AddYears(-120))
                {
                    throw AppException.Validation("La date de naissance est invalide.");
                }
            }

            user.Patient.DateOfBirth = request.DateOfBirth;
        }

        if (user.Doctor is not null)
        {
            user.Doctor.Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();
        }

        await _db.SaveChangesAsync(cancellationToken);
        return _profiles.Map(user);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await LoadAsync(cancellationToken);
        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            throw AppException.Validation("Le mot de passe actuel est incorrect.");
        }

        PasswordRules.EnsureValid(request.NewPassword);
        if (request.CurrentPassword == request.NewPassword)
        {
            throw AppException.Validation("Le nouveau mot de passe doit être différent de l'ancien.");
        }

        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        await _tokens.RevokeAllAsync(user.Id, cancellationToken);
    }

    private Task<User> LoadAsync(CancellationToken cancellationToken) =>
        _db.Users
            .Include(user => user.Patient)
            .Include(user => user.Doctor)
            .ThenInclude(doctor => doctor!.Specialty)
            .FirstAsync(user => user.Id == _current.UserId, cancellationToken);
}
