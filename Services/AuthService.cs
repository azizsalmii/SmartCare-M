using Microsoft.AspNetCore.Identity;
using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;
using SmartCare.API.Models;

namespace SmartCare.API.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
    Task ForgotPasswordAsync(string email, CancellationToken cancellationToken);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
}

public sealed class AuthService : IAuthService
{
    private readonly SmartCareDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly ITokenService _tokens;
    private readonly IEmailSender _email;
    private readonly IClock _clock;
    private readonly ClinicTime _clinic;
    private readonly ProfileMapper _profiles;

    public AuthService(
        SmartCareDbContext db,
        IPasswordHasher<User> hasher,
        ITokenService tokens,
        IEmailSender email,
        IClock clock,
        ClinicTime clinic,
        ProfileMapper profiles)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        _email = email;
        _clock = clock;
        _clinic = clinic;
        _profiles = profiles;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        PasswordRules.EnsureValid(request.Password);
        EnsureBirthDate(request.DateOfBirth);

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
            Role = UserRole.Patient,
            IsActive = true,
            CreatedAtUtc = _clock.UtcNow,
            Patient = new Patient { DateOfBirth = request.DateOfBirth }
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);
        _db.Users.Add(user);
        await SaveUniqueAsync(cancellationToken);
        return await IssueAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var user = await Users().FirstOrDefaultAsync(item => item.Email == email, cancellationToken);
        if (user is null || _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            throw AppException.Unauthorized("E-mail ou mot de passe incorrect.", ErrorCodes.InvalidCredentials);
        }

        if (!user.IsActive)
        {
            throw new AppException(StatusCodes.Status403Forbidden, ErrorCodes.AccountInactive, "Ce compte est désactivé.");
        }

        return await IssueAsync(user, cancellationToken);
    }

    public Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken cancellationToken) =>
        _tokens.RefreshAsync(refreshToken, cancellationToken);

    public Task LogoutAsync(string refreshToken, CancellationToken cancellationToken) =>
        _tokens.LogoutAsync(refreshToken, cancellationToken);

    public async Task ForgotPasswordAsync(string email, CancellationToken cancellationToken)
    {
        if (!_email.IsConfigured)
        {
            throw new AppException(
                StatusCodes.Status503ServiceUnavailable,
                ErrorCodes.EmailNotConfigured,
                "L'envoi d'e-mails n'est pas configuré. La réinitialisation du mot de passe est indisponible.");
        }

        var normalized = NormalizeEmail(email);
        var user = await _db.Users.FirstOrDefaultAsync(item => item.Email == normalized && item.IsActive, cancellationToken);
        if (user is null)
        {
            return;
        }

        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var previous = await _db.PasswordResetTokens
            .Where(token => token.UserId == user.Id && token.UsedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var token in previous)
        {
            token.UsedAtUtc = _clock.UtcNow;
        }

        _db.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = TokenService.Hash(raw),
            ExpiresAtUtc = _clock.UtcNow.AddMinutes(30)
        });
        await _db.SaveChangesAsync(cancellationToken);

        await _email.SendAsync(
            user.Email,
            "Réinitialisation du mot de passe SmartCare",
            $"Utilisez ce jeton pour choisir un nouveau mot de passe. Il expire dans 30 minutes.\n{raw}",
            cancellationToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        PasswordRules.EnsureValid(request.NewPassword);
        var email = NormalizeEmail(request.Email);
        var hash = TokenService.Hash(request.Token.Trim());
        var token = await _db.PasswordResetTokens
            .Include(item => item.User)
            .FirstOrDefaultAsync(item => item.TokenHash == hash && item.User.Email == email, cancellationToken);

        if (token is null || token.UsedAtUtc is not null || token.ExpiresAtUtc <= _clock.UtcNow || !token.User.IsActive)
        {
            throw AppException.Validation("Le jeton de réinitialisation est invalide ou expiré.");
        }

        token.UsedAtUtc = _clock.UtcNow;
        token.User.PasswordHash = _hasher.HashPassword(token.User, request.NewPassword);
        await _tokens.RevokeAllAsync(token.UserId, cancellationToken);
    }

    private async Task<AuthResponse> IssueAsync(User user, CancellationToken cancellationToken)
    {
        var (access, accessExpires) = _tokens.CreateAccessToken(user);
        var (refresh, refreshExpires) = await _tokens.IssueRefreshTokenAsync(user, cancellationToken);
        return new AuthResponse(access, accessExpires, refresh, refreshExpires, _profiles.Map(user));
    }

    private IQueryable<User> Users() => _db.Users
        .Include(user => user.Patient)
        .Include(user => user.Doctor)
        .ThenInclude(doctor => doctor!.Specialty);

    private void EnsureBirthDate(DateOnly? dateOfBirth)
    {
        if (dateOfBirth is null)
        {
            return;
        }

        var today = _clinic.ClinicDate(_clinic.UtcNow);
        if (dateOfBirth > today || dateOfBirth < today.AddYears(-120))
        {
            throw AppException.Validation("La date de naissance est invalide.");
        }
    }

    private async Task SaveUniqueAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (DbErrors.IsUniqueViolation(exception))
        {
            throw AppException.Conflict("Un compte existe déjà avec cet e-mail.");
        }
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
