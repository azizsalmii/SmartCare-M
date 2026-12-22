using SmartCare.API.Models;
using SmartCare.API.Settings;

namespace SmartCare.API.Services;

public interface ICurrentUserService
{
    int UserId { get; }
    UserRole Role { get; }
}

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int UserId
    {
        get
        {
            var sub = _httpContextAccessor.HttpContext?.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (!int.TryParse(sub, out var userId))
            {
                throw Exceptions.AppException.Unauthorized("Session invalide.");
            }

            return userId;
        }
    }

    public UserRole Role
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirstValue(JwtSettings.RoleClaimType);
            if (!Enum.TryParse<UserRole>(value, out var role))
            {
                throw Exceptions.AppException.Unauthorized("Session invalide.");
            }

            return role;
        }
    }
}
