using Microsoft.AspNetCore.Identity;
using SmartCare.API.Models;
using SmartCare.API.Services;

namespace SmartCare.API.Data;

public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminSeeder");
        var configuration = provider.GetRequiredService<IConfiguration>();
        var db = provider.GetRequiredService<SmartCareDbContext>();
        var hasher = provider.GetRequiredService<IPasswordHasher<User>>();
        var clock = provider.GetRequiredService<IClock>();

        var email = configuration["Admin:Email"]?.Trim().ToLowerInvariant();
        var password = configuration["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Admin seed skipped: Admin:Email or Admin:Password is not configured.");
            return;
        }

        PasswordRules.EnsureValid(password);

        var exists = await db.Users.AnyAsync(user => user.Email == email);
        if (exists)
        {
            logger.LogInformation("Admin seed skipped: account already exists.");
            return;
        }

        var user = new User
        {
            Email = email,
            FirstName = configuration["Admin:FirstName"]?.Trim() is { Length: > 0 } first ? first : "Admin",
            LastName = configuration["Admin:LastName"]?.Trim() is { Length: > 0 } last ? last : "SmartCare",
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAtUtc = clock.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        logger.LogInformation("Admin account created for {Email}.", email);
    }
}
