using Microsoft.EntityFrameworkCore.Design;
using SmartCare.API.Data;

namespace SmartCare.API;

public sealed class SmartCareDbContextFactory : IDesignTimeDbContextFactory<SmartCareDbContext>
{
    public SmartCareDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var options = new DbContextOptionsBuilder<SmartCareDbContext>()
            .UseSqlServer(configuration.GetConnectionString("DefaultConnection"))
            .Options;
        return new SmartCareDbContext(options);
    }
}
