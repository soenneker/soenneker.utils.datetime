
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
}
