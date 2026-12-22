using Microsoft.IdentityModel.Tokens;
using SmartCare.API.Contracts;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;
using SmartCare.API.Models;
using SmartCare.API.Settings;

namespace SmartCare.API.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateAccessToken(User user);
    Task<(string Token, DateTime ExpiresAtUtc)> IssueRefreshTokenAsync(User user, CancellationToken cancellationToken);
    Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
    Task RevokeAllAsync(int userId, CancellationToken cancellationToken);
}

public sealed class TokenService : ITokenService
{
    private readonly SmartCareDbContext _db;
    private readonly JwtSettings _jwt;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IClock _clock;
    private readonly ProfileMapper _profiles;

    public TokenService(
        SmartCareDbContext db,
        IOptions<JwtSettings> jwt,
        IHttpContextAccessor httpContextAccessor,
        IClock clock,
        ProfileMapper profiles)
    {
        _db = db;
        _jwt = jwt.Value;
        _httpContextAccessor = httpContextAccessor;
        _clock = clock;
        _profiles = profiles;
    }

    public (string Token, DateTime ExpiresAtUtc) CreateAccessToken(User user)
    {
        var expires = _clock.UtcNow.AddMinutes(_jwt.ExpirationMinutes);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtSettings.RoleClaimType, user.Role.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            ],
            notBefore: _clock.UtcNow,
            expires: expires,
            signingCredentials: credentials);
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public async Task<(string Token, DateTime ExpiresAtUtc)> IssueRefreshTokenAsync(User user, CancellationToken cancellationToken)
    {
        var raw = CreateRawToken();
        var expires = _clock.UtcNow.AddDays(_jwt.RefreshTokenDays);
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = Hash(raw),
            ExpiresAtUtc = expires,
            CreatedAtUtc = _clock.UtcNow,
            CreatedByIp = ClientIp()
        });
        await _db.SaveChangesAsync(cancellationToken);
        return (raw, expires);
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw AppException.Unauthorized("Jeton de rafraîchissement invalide.", ErrorCodes.InvalidToken);
        }

        var hash = Hash(refreshToken.Trim());
        var stored = await _db.RefreshTokens.Include(token => token.User)
            .ThenInclude(user => user.Patient)
            .Include(token => token.User)
            .ThenInclude(user => user.Doctor)
            .ThenInclude(doctor => doctor!.Specialty)
            .FirstOrDefaultAsync(token => token.TokenHash == hash, cancellationToken);

        if (stored is null)
        {
            throw AppException.Unauthorized("Jeton de rafraîchissement invalide.", ErrorCodes.InvalidToken);
        }

        if (stored.RevokedAtUtc is not null)
        {
            await RevokeAllAsync(stored.UserId, cancellationToken);
            throw AppException.Unauthorized("Jeton de rafraîchissement révoqué.", ErrorCodes.InvalidToken);
        }

        if (stored.ExpiresAtUtc <= _clock.UtcNow || !stored.User.IsActive)
        {
            stored.RevokedAtUtc = _clock.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
            throw AppException.Unauthorized("Jeton de rafraîchissement invalide.", ErrorCodes.InvalidToken);
        }

        var raw = CreateRawToken();
        var expires = _clock.UtcNow.AddDays(_jwt.RefreshTokenDays);
        stored.RevokedAtUtc = _clock.UtcNow;
        stored.ReplacedByTokenHash = Hash(raw);
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = stored.UserId,
            TokenHash = stored.ReplacedByTokenHash,
            ExpiresAtUtc = expires,
            CreatedAtUtc = _clock.UtcNow,
            CreatedByIp = ClientIp()
        });
        await _db.SaveChangesAsync(cancellationToken);

        var (access, accessExpires) = CreateAccessToken(stored.User);
        return new AuthResponse(access, accessExpires, raw, expires, _profiles.Map(stored.User));
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var hash = Hash(refreshToken.Trim());
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == hash, cancellationToken);
        if (stored is null || stored.RevokedAtUtc is not null)
        {
            return;
        }

        stored.RevokedAtUtc = _clock.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllAsync(int userId, CancellationToken cancellationToken)
    {
        var active = await _db.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var token in active)
        {
            token.RevokedAtUtc = _clock.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private string? ClientIp()
    {
        var ip = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
        return ip is { Length: > 64 } ? ip[..64] : ip;
    }

    public static string Hash(string raw)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes);
    }

    private static string CreateRawToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        .TrimEnd('=')
        .Replace('+', '-')
        .Replace('/', '_');
}
