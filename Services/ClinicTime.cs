using SmartCare.API.Exceptions;
using SmartCare.API.Settings;

namespace SmartCare.API.Services;

public interface IClock
{
    DateTime UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

public sealed class ClinicTime
{
    private readonly TimeZoneInfo _timeZone;
    private readonly IClock _clock;
    private readonly ClinicSettings _settings;

    public ClinicTime(IOptions<ClinicSettings> options, IClock clock)
    {
        _settings = options.Value;
        _clock = clock;
        _timeZone = Resolve(_settings.TimeZoneId);
    }

    public ClinicSettings Settings => _settings;
    public string TimeZoneId => _timeZone.Id;
    public DateTime UtcNow => DateTime.SpecifyKind(_clock.UtcNow, DateTimeKind.Utc);

    public DateTime ToClinic(DateTime utc)
    {
        var specified = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(specified, _timeZone);
    }

    public DateOnly ClinicDate(DateTime utc) => DateOnly.FromDateTime(ToClinic(utc));

    public DateTime ToUtc(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(local, _timeZone);
    }

    public DateTime NormalizeUtc(DateTimeOffset value)
    {
        var utc = value.ToUniversalTime().UtcDateTime;
        return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, 0, DateTimeKind.Utc);
    }

    private static TimeZoneInfo Resolve(string? id)
    {
        var candidate = string.IsNullOrWhiteSpace(id) ? "Africa/Tunis" : id;
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(candidate);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("W. Central Africa Standard Time");
        }
        catch (InvalidTimeZoneException)
        {
            throw new AppException(StatusCodes.Status500InternalServerError, ErrorCodes.Server, "Le fuseau horaire de la clinique est invalide.");
        }
    }
}
