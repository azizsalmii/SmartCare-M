using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartCare.API.Data;
using SmartCare.API.Models;
using SmartCare.API.Services;

namespace SmartCare.API.Tests;

public sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = DateTime.UtcNow;
}

public sealed class SmartCareFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _keepAlive;
    public FakeClock Clock { get; } = new() { UtcNow = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc) };

    public SmartCareFactory()
    {
        var name = "sc" + Guid.NewGuid().ToString("N");
        var connectionString = $"Data Source=file:{name}?mode=memory&cache=shared";
        _keepAlive = new SqliteConnection(connectionString);
        _keepAlive.Open();
        ConnectionString = connectionString;
    }

    public string ConnectionString { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Jwt:Key", new string('k', 48));
        builder.UseSetting("Jwt:Issuer", "SmartCare.API");
        builder.UseSetting("Jwt:Audience", "SmartCare.Clients");
        builder.UseSetting("Jwt:ExpirationMinutes", "60");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=(localdb)\\mssqllocaldb;Database=SmartCare_UnusedByTests;Trusted_Connection=True;TrustServerCertificate=True");
        builder.UseSetting("Clinic:TimeZoneId", "Africa/Tunis");
        builder.ConfigureTestServices(services =>
        {
            RemoveService<DbContextOptions<SmartCareDbContext>>(services);
            RemoveService<SmartCareDbContext>(services);
            services.AddDbContext<SmartCareDbContext>(options => options.UseSqlite(ConnectionString));
            RemoveService<IClock>(services);
            services.AddSingleton<IClock>(Clock);
            foreach (var descriptor in services.Where(item => item.ImplementationType == typeof(AppointmentReminderWorker)).ToList())
            {
                services.Remove(descriptor);
            }
        });
    }

    private static void RemoveService<T>(IServiceCollection services)
    {
        foreach (var descriptor in services.Where(item => item.ServiceType == typeof(T)).ToList())
        {
            services.Remove(descriptor);
        }
    }

    public async Task ResetAsync()
    {
        Clock.UtcNow = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartCareDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
    }

    public HttpClient Authed(string accessToken)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await _keepAlive.DisposeAsync();
        await base.DisposeAsync();
    }
}

public abstract class IntegrationTest : IClassFixture<SmartCareFactory>, IAsyncLifetime
{
    protected IntegrationTest(SmartCareFactory factory)
    {
        Factory = factory;
    }

    protected SmartCareFactory Factory { get; }

    public async Task InitializeAsync() => await Factory.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    protected static async Task<string?> ErrorCodeAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.TryGetProperty("code", out var code) ? code.GetString() : null;
    }
}

public static class TestData
{
    public static async Task<int> SpecialtyAsync(SmartCareFactory factory, string name = "Cardiologie")
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartCareDbContext>();
        var specialty = new Specialty { Name = name, IsActive = true };
        db.Specialties.Add(specialty);
        await db.SaveChangesAsync();
        return specialty.Id;
    }

    public static async Task<(int UserId, int? PatientId, int? DoctorId, string Token)> UserAsync(
        SmartCareFactory factory,
        UserRole role,
        string email,
        int? specialtyId = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartCareDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var tokens = scope.ServiceProvider.GetRequiredService<ITokenService>();
        var user = new User
        {
            Email = email,
            FirstName = role == UserRole.Doctor ? "Ines" : "Amir",
            LastName = role == UserRole.Doctor ? "Ben Ali" : "Trabelsi",
            Role = role,
            IsActive = true,
            CreatedAtUtc = factory.Clock.UtcNow
        };
        if (role == UserRole.Patient)
        {
            user.Patient = new Patient { DateOfBirth = new DateOnly(1992, 4, 3) };
        }

        if (role == UserRole.Doctor)
        {
            user.Doctor = new Doctor
            {
                SpecialtyId = specialtyId ?? throw new InvalidOperationException("Specialty is required."),
                ConsultationDurationMinutes = 30
            };
        }

        user.PasswordHash = hasher.HashPassword(user, "Password1!");
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return (user.Id, user.Patient?.Id, user.Doctor?.Id, tokens.CreateAccessToken(user).Token);
    }

    public static async Task OpenDayAsync(SmartCareFactory factory, int doctorId, DateOnly date)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartCareDbContext>();
        db.DoctorAvailabilities.Add(new DoctorAvailability
        {
            DoctorId = doctorId,
            DayOfWeek = date.DayOfWeek,
            StartTime = new TimeOnly(8, 0),
            EndTime = new TimeOnly(12, 0)
        });
        await db.SaveChangesAsync();
    }

    public static async Task<DateTime> TomorrowSlotUtcAsync(SmartCareFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var clinic = scope.ServiceProvider.GetRequiredService<ClinicTime>();
        var date = clinic.ClinicDate(factory.Clock.UtcNow).AddDays(1);
        return clinic.ToUtc(date, new TimeOnly(8, 0));
    }
}
