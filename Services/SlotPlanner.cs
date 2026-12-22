namespace SmartCare.API.Services;

public readonly record struct TimeWindow(DayOfWeek Day, TimeOnly Start, TimeOnly End);

public readonly record struct BusyInterval(DateTime StartUtc, DateTime EndUtc, int? AppointmentId = null);

public static class SlotPlanner
{
    public static IReadOnlyList<(DateTime StartUtc, DateTime EndUtc)> GetSlots(
        DateOnly date,
        int durationMinutes,
        IEnumerable<TimeWindow> windows,
        bool absent,
        IEnumerable<BusyInterval> busy,
        DateTime utcNow,
        Func<DateOnly, TimeOnly, DateTime> toUtc)
    {
        if (absent || durationMinutes <= 0)
        {
            return [];
        }

        var busyList = busy.ToList();
        var results = new List<(DateTime StartUtc, DateTime EndUtc)>();
        foreach (var window in windows.Where(item => item.Day == date.DayOfWeek).OrderBy(item => item.Start))
        {
            var cursor = window.Start.ToTimeSpan();
            var windowEnd = window.End.ToTimeSpan();
            var step = TimeSpan.FromMinutes(durationMinutes);
            while (cursor + step <= windowEnd)
            {
                var startTime = TimeOnly.FromTimeSpan(cursor);
                var startUtc = DateTime.SpecifyKind(toUtc(date, startTime), DateTimeKind.Utc);
                var endUtc = startUtc.AddMinutes(durationMinutes);
                var overlaps = busyList.Any(item => item.StartUtc < endUtc && item.EndUtc > startUtc);
                if (startUtc > utcNow && !overlaps)
                {
                    results.Add((startUtc, endUtc));
                }

                cursor += step;
            }
        }

        return results;
    }
}
