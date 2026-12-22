using SmartCare.API.Services;

namespace SmartCare.API.Tests;

public class SlotPlannerTests
{
    [Fact]
    public void SkipsBusyAbsentAndPastSlots()
    {
        var date = new DateOnly(2026, 12, 23);
        var windows = new[] { new TimeWindow(date.DayOfWeek, new TimeOnly(9, 0), new TimeOnly(10, 0)) };
        DateTime ToUtc(DateOnly day, TimeOnly time) => day.ToDateTime(time, DateTimeKind.Utc);
        var now = new DateTime(2026, 12, 23, 8, 30, 0, DateTimeKind.Utc);
        var busy = new[] { new BusyInterval(new DateTime(2026, 12, 23, 9, 30, 0, DateTimeKind.Utc), new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc)) };

        var open = SlotPlanner.GetSlots(date, 30, windows, absent: false, busy, now, ToUtc);
        var absent = SlotPlanner.GetSlots(date, 30, windows, absent: true, busy, now, ToUtc);

        Assert.Equal(new DateTime(2026, 12, 23, 9, 0, 0, DateTimeKind.Utc), Assert.Single(open).StartUtc);
        Assert.Empty(absent);
    }
}
