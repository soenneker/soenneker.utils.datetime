using Soenneker.Extensions.DateTime;
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Soenneker.Extensions.DateTime.Month;
using Soenneker.Extensions.DateTime.Week;

namespace Soenneker.Utils.DateTime;

/// <summary>
/// A utility library for helpful DateTime related operations
/// </summary>
public static class DateTimeUtil
{
    /// <summary>
    /// Builds a new <see cref="System.DateTime"/> instance representing a UTC date and time, 
    /// with optional year, month, day, hour, minute, and second parameters. If any of these parameters
    /// are not provided, the current UTC date and time values are used as defaults.
    /// </summary>
    /// <remarks>
    /// The current UTC date and time is used to fill in any parameters not provided. This approach ensures that the method
    /// is efficient by avoiding unnecessary null checks.
    /// </remarks>
    /// <param name="year">The year component of the date and time. Defaults to the current UTC year if null.</param>
    /// <param name="month">The month component of the date and time. Defaults to the current UTC month if null.</param>
    /// <param name="day">The day component of the date and time. Defaults to the current UTC day if null.</param>
    /// <param name="hour">The hour component of the date and time. Defaults to the current UTC hour if null.</param>
    /// <param name="minute">The minute component of the date and time. Defaults to the current UTC minute if null.</param>
    /// <param name="second">The second component of the date and time. Defaults to the current UTC second if null.</param>
    /// <returns>A <see cref="System.DateTime"/> object set to the specified date and time in UTC.</returns>
    [Pure]
    public static System.DateTime CreateUtcDateTime(int? year = null, int? month = null, int? day = null, int? hour = null, int? minute = null, int? second = null)
    {
        if (year.HasValue && month.HasValue && day.HasValue && hour.HasValue && minute.HasValue && second.HasValue)
            return new System.DateTime(year.Value, month.Value, day.Value, hour.Value, minute.Value, second.Value, DateTimeKind.Utc);

        System.DateTime now = System.DateTime.UtcNow;
        if (year is null && month is null && day is null && hour is null && minute is null && second is null)
            return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));

        return new System.DateTime(year ?? now.Year, month ?? now.Month, day ?? now.Day, hour ?? now.Hour, minute ?? now.Minute,
            second ?? now.Second, DateTimeKind.Utc);
    }

    /// <summary>
    /// Builds a new <see cref="System.DateTime"/> instance representing a date and time 
    /// interpreted in a specific time zone, with optional year, month, day, hour, minute, and second parameters.
    /// If any parameter is not provided, the current value in that time zone is used as its default.
    /// </summary>
    /// <remarks>
    /// The supplied components represent wall-clock time in <paramref name="timeZoneInfo"/>. The returned value is the corresponding UTC instant.
    /// </remarks>
    /// <param name="timeZoneInfo">The <see cref="TimeZoneInfo"/> representing the target time zone for the date and time.</param>
    /// <param name="year">The year component, or the current year in the specified time zone.</param>
    /// <param name="month">The month component, or the current month in the specified time zone.</param>
    /// <param name="day">The day component, or the current day in the specified time zone.</param>
    /// <param name="hour">The hour component, or the current hour in the specified time zone.</param>
    /// <param name="minute">The minute component, or the current minute in the specified time zone.</param>
    /// <param name="second">The second component, or the current second in the specified time zone.</param>
    /// <returns>The UTC instant represented by the wall-clock components in <paramref name="timeZoneInfo"/>.</returns>
    [Pure]
    public static System.DateTime CreateTzDateTime(TimeZoneInfo timeZoneInfo, int? year = null, int? month = null, int? day = null, int? hour = null, int? minute = null, int? second = null)
    {
        if (ReferenceEquals(timeZoneInfo, TimeZoneInfo.Utc))
            return CreateUtcDateTime(year, month, day, hour, minute, second);

        System.DateTime now = year.HasValue && month.HasValue && day.HasValue && hour.HasValue && minute.HasValue && second.HasValue
            ? default
            : TimeZoneInfo.ConvertTimeFromUtc(System.DateTime.UtcNow, timeZoneInfo);

        var wallTime = new System.DateTime(year ?? now.Year, month ?? now.Month, day ?? now.Day, hour ?? now.Hour, minute ?? now.Minute,
            second ?? now.Second, DateTimeKind.Unspecified);

        return TimeZoneInfo.ConvertTimeToUtc(wallTime, timeZoneInfo);
    }

    /// <summary>
    /// Generates a list of weekly date ranges between the specified start and end dates, based on the given time zone.
    /// </summary>
    /// <param name="startAt">The start date and time.</param>
    /// <param name="endAt">The end date and time.</param>
    /// <param name="timeZoneInfo">The time zone to consider for week calculations.</param>
    /// <returns>
    /// A list of tuples, each containing a weekly start and end date within the specified range.
    /// </returns>
    /// <remarks>
    /// The method ensures that each week starts and ends according to the specified time zone's week start.
    /// </remarks>
    [Pure]
    public static List<(System.DateTime startAt, System.DateTime endAt)> GetWeeklyDateTimesBetween(System.DateTime startAt, System.DateTime endAt, TimeZoneInfo timeZoneInfo)
    {
        const long ticksPerWeek = 7 * TimeSpan.TicksPerDay;
        if (ReferenceEquals(timeZoneInfo, TimeZoneInfo.Utc))
            return GetUtcWeeklyDateTimesBetween(startAt, endAt);

        System.DateTime startDate = startAt.ToStartOfTzWeek(timeZoneInfo);
        System.DateTime nextStart = startDate.ToStartOfNextTzWeek(timeZoneInfo);
        int capacity = endAt < nextStart ? 1 : 2;
        if (endAt > nextStart)
        {
            // Count calendar weeks in local time, including short and long DST weeks.
            long endLocalTicks = TimeZoneInfo.ConvertTimeFromUtc(System.DateTime.SpecifyKind(endAt, DateTimeKind.Utc), timeZoneInfo).Ticks;
            // Round the UTC instant of local Monday midnight to its corresponding Monday.
            long firstWeek = (startDate.Ticks + ticksPerWeek / 2) / ticksPerWeek;
            capacity = 1 + (int)(endLocalTicks / ticksPerWeek - firstWeek);
        }

        var result = new List<(System.DateTime startAt, System.DateTime endAt)>(capacity);
        result.Add((startDate, nextStart.AddTicks(-1)));
        while (nextStart <= endAt)
        {
            startDate = nextStart;
            nextStart = startDate.ToStartOfNextTzWeek(timeZoneInfo);
            result.Add((startDate, nextStart.AddTicks(-1)));
        }

        return result;
    }


    /// <summary>
    /// Generates a list of monthly date ranges between the specified start and end dates, based on the given time zone.
    /// </summary>
    /// <param name="startAt">The start date and time.</param>
    /// <param name="endAt">The end date and time.</param>
    /// <param name="timeZoneInfo">The time zone to consider for month calculations.</param>
    /// <returns>
    /// A list of tuples, each containing a monthly start and end date within the specified range.
    /// </returns>
    /// <remarks>
    /// The method ensures that each month starts and ends according to the specified time zone's month start.
    /// </remarks>
    [Pure]
    public static List<(System.DateTime startAt, System.DateTime endAt)> GetMonthlyDateTimesBetween(System.DateTime startAt, System.DateTime endAt, TimeZoneInfo timeZoneInfo)
    {
        if (ReferenceEquals(timeZoneInfo, TimeZoneInfo.Utc))
            return GetUtcMonthlyDateTimesBetween(startAt, endAt);

        System.DateTime startDate = startAt.ToStartOfTzMonth(timeZoneInfo);
        System.DateTime nextStart = startDate.ToStartOfNextTzMonth(timeZoneInfo);
        int capacity = endAt < nextStart ? 1 : 2;
        if (endAt > nextStart)
        {
            // The midpoint of a full local month is in the same calendar month in UTC.
            var middle = new System.DateTime((startDate.Ticks + nextStart.Ticks) / 2, DateTimeKind.Utc);
            System.DateTime last = System.DateTime.SpecifyKind(endAt, DateTimeKind.Utc);
            // Only dates near a month boundary can cross into another month.
            if (last.Day is 1 or >= 28)
                last = TimeZoneInfo.ConvertTimeFromUtc(last, timeZoneInfo);
            capacity = 1 + (last.Year - middle.Year) * 12 + last.Month - middle.Month;
        }

        var result = new List<(System.DateTime startAt, System.DateTime endAt)>(capacity);
        result.Add((startDate, nextStart.AddTicks(-1)));
        while (nextStart <= endAt)
        {
            startDate = nextStart;
            nextStart = startDate.ToStartOfNextTzMonth(timeZoneInfo);
            result.Add((startDate, nextStart.AddTicks(-1)));
        }

        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static List<(System.DateTime startAt, System.DateTime endAt)> GetUtcWeeklyDateTimesBetween(System.DateTime startAt, System.DateTime endAt)
    {
        const long ticksPerWeek = 7 * TimeSpan.TicksPerDay;
        // The DateTime epoch is a Monday. Weeks in UTC always have exactly seven days.
        long first = startAt.Ticks / ticksPerWeek * ticksPerWeek;
        int count = 1 + (int)(Math.Max(0L, endAt.Ticks - first) / ticksPerWeek);
        var weeks = new List<(System.DateTime, System.DateTime)>(count);
        CollectionsMarshal.SetCount(weeks, count);
        Span<(System.DateTime, System.DateTime)> ranges = CollectionsMarshal.AsSpan(weeks);
        for (int i = 0; i < ranges.Length; i++, first += ticksPerWeek)
        {
            var start = new System.DateTime(first, DateTimeKind.Utc);
            ranges[i] = (start, start.AddTicks(ticksPerWeek - 1));
        }

        return weeks;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static List<(System.DateTime startAt, System.DateTime endAt)> GetUtcMonthlyDateTimesBetween(System.DateTime startAt, System.DateTime endAt)
    {
        (int year, int month, _) = startAt;
        (int lastYear, int lastMonth, _) = System.DateTime.SpecifyKind(endAt, DateTimeKind.Utc);
        int count = Math.Max(1, (lastYear - year) * 12 + lastMonth - month + 1);
        var months = new List<(System.DateTime, System.DateTime)>(count);
        CollectionsMarshal.SetCount(months, count);
        Span<(System.DateTime, System.DateTime)> ranges = CollectionsMarshal.AsSpan(months);
        var start = new System.DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);

        const long day = TimeSpan.TicksPerDay;
        ReadOnlySpan<long> monthTicks = [31 * day, 28 * day, 31 * day, 30 * day, 31 * day, 30 * day,
                                         31 * day, 31 * day, 30 * day, 31 * day, 30 * day, 31 * day];
        for (int i = 0; i < ranges.Length; i++)
        {
            long ticks = monthTicks[month - 1];
            if (month == 2 && System.DateTime.IsLeapYear(year))
                ticks += day;

            // Preserve AddMonths' exception for December 9999.
            System.DateTime next = month == 12 && year == 9999 ? start.AddMonths(1) : start.AddTicks(ticks);
            ranges[i] = (start, next.AddTicks(-1));
            start = next;
            if (++month > 12)
            {
                month = 1;
                year++;
            }
        }

        return months;
    }
}
