using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace SmartCare.API.Data;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly SmartCareDbContext _db;

    public DatabaseHealthCheck(SmartCareDbContext db)
    {
        _db = db;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var canConnect = await _db.Database.CanConnectAsync(cancellationToken);
        return canConnect
            ? HealthCheckResult.Healthy("Database connection succeeded.")
            : HealthCheckResult.Unhealthy("Database connection failed.");
    }
}
