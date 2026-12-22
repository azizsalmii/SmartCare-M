using SmartCare.API.Services;

namespace SmartCare.API;

public static class SmartCareServices
{
    public static IServiceCollection AddSmartCareExtras(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ClinicTime>();
        services.AddScoped<ProfileMapper>();
        services.AddScoped<ScheduleGuard>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddHostedService<AppointmentReminderWorker>();
        return services;
    }
}
