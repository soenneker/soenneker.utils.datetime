using System;


namespace Soenneker.Utils.DateTime.Tests;

public class DateTimeUtilTests
{
    [Test]
    public void Defaults_use_utc_at_whole_second_precision()
    {
        System.DateTime start = System.DateTime.UtcNow.AddSeconds(-1);
        System.DateTime now = DateTimeUtil.CreateUtcDateTime();
        if (now.Kind != System.DateTimeKind.Utc || now.Ticks % System.TimeSpan.TicksPerSecond != 0 ||
            now < start || now > System.DateTime.UtcNow)
            throw new System.InvalidOperationException("Expected the current UTC second.");

        if (DateTimeUtil.CreateUtcDateTime(second: 42).Second != 42)
            throw new System.InvalidOperationException("The specified second must override the clock.");
    }

    [Test]
    [Arguments(1, 17)]
    [Arguments(7, 16)]
    public void Fully_specified_time_uses_the_target_dates_offset(int month, int utcHour)
    {
        System.TimeZoneInfo zone = System.TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        System.DateTime result = DateTimeUtil.CreateTzDateTime(zone, 2024, month, 15, 12, 0, 0);
        if (result != DateTimeUtil.CreateUtcDateTime(2024, month, 15, utcHour, 0, 0))
            throw new System.InvalidOperationException("Incorrect UTC conversion.");
    }

    [Test]
    public void Utc_ranges_use_instants_and_include_the_first_tick_of_the_next_period()
    {
        var monday = new System.DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        System.DateTime shifted = System.DateTime.SpecifyKind(monday, DateTimeKind.Unspecified);
        var weeks = DateTimeUtil.GetWeeklyDateTimesBetween(shifted, shifted.AddDays(7), TimeZoneInfo.Utc);
        var months = DateTimeUtil.GetMonthlyDateTimesBetween(shifted, shifted.AddMonths(1), TimeZoneInfo.Utc);
        if (weeks.Count != 2 || weeks[0].startAt.Kind != DateTimeKind.Utc || !weeks[0].startAt.Equals(monday) || weeks[0].endAt != monday.AddDays(7).AddTicks(-1) ||
            months.Count != 2 || months[0].startAt.Kind != DateTimeKind.Utc || !months[0].startAt.Equals(monday) || months[1].endAt != monday.AddMonths(2).AddTicks(-1))
            throw new InvalidOperationException("UTC boundaries must include the leap day and preserve tick precision.");

        if (DateTimeUtil.GetMonthlyDateTimesBetween(monday, monday.AddDays(-7), TimeZoneInfo.Utc).Count != 1 ||
            DateTimeUtil.GetWeeklyDateTimesBetween(monday, monday.AddDays(-7), TimeZoneInfo.Utc).Count != 1)
            throw new InvalidOperationException("Reversed ranges must still return the first period.");
    }

    [Test]
    public void Local_ranges_do_not_resize_when_the_offset_changes()
    {
        TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var first = new System.DateTime(2024, 1, 1, 5, 0, 0, DateTimeKind.Utc);
        var last = new System.DateTime(2024, 3, 11, 4, 0, 0, DateTimeKind.Utc);
        var weeks = DateTimeUtil.GetWeeklyDateTimesBetween(first, last, zone);
        if (weeks.Count != 11 || weeks.Capacity != weeks.Count || weeks[^1].startAt != last || weeks[^2].endAt != last.AddTicks(-1))
            throw new InvalidOperationException("Expected the eleventh local week after the spring transition.");

        TimeZoneInfo tokyo = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");
        var months = DateTimeUtil.GetMonthlyDateTimesBetween(first, first.AddMonths(1).AddHours(-14), tokyo);
        if (months.Count != 2 || months.Capacity != months.Count || months[1].startAt != first.AddMonths(1).AddHours(-14))
            throw new InvalidOperationException("Expected the first tick of February in Tokyo.");
    }

    [Test]
    [Arguments(1900, 28)]
    [Arguments(2000, 29)]
    [Arguments(2024, 29)]
    public void Utc_months_cross_year_end_and_observe_leap_years(int year, int days)
    {
        var start = new System.DateTime(year - 1, 12, 15, 0, 0, 0, DateTimeKind.Utc);
        var ranges = DateTimeUtil.GetMonthlyDateTimesBetween(start, start.AddMonths(3), TimeZoneInfo.Utc);
        if (ranges.Count != 4 || ranges[2].startAt.Month != 2 || ranges[2].endAt.Day != days)
            throw new InvalidOperationException("Incorrect February range.");

        for (int i = 1; i < ranges.Count; i++)
        {
            if (ranges[i - 1].endAt.AddTicks(1) != ranges[i].startAt)
                throw new InvalidOperationException("Month boundaries must be contiguous.");
        }
    }

    [Test]
    public void Utc_months_match_calendar_boundaries_across_centuries()
    {
        var start = new System.DateTime(1899, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var ranges = DateTimeUtil.GetMonthlyDateTimesBetween(start, start.AddMonths(2420), TimeZoneInfo.Utc);
        if (ranges.Count != 2421)
            throw new InvalidOperationException("Incorrect month count.");

        for (int i = 0; i < ranges.Count; i++)
        {
            if (ranges[i].startAt != start.AddMonths(i) || ranges[i].endAt != start.AddMonths(i + 1).AddTicks(-1))
                throw new InvalidOperationException($"Incorrect range for month {i}.");
        }
    }
}
