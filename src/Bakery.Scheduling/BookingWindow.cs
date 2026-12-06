namespace Bakery.Scheduling;

/// <summary>Which pickup dates customers can order for: today to 7 days ahead (AC-002), before the previous day's cutoff (AC-005).</summary>
public static class BookingWindow
{
    public const int DaysAhead = 7;

    /// <summary>Dates a customer may look at, bookable or not: today to <see cref="DaysAhead"/> days ahead.</summary>
    public static bool IsInWindow(DateOnly date, DateOnly today) => date >= today && date <= today.AddDays(DaysAhead);

    public static bool IsBookable(DateOnly date, DateTimeOffset now, TimeZoneInfo tz, TimeOnly cutoff)
    {
        ArgumentNullException.ThrowIfNull(tz);
        var local = TimeZoneInfo.ConvertTime(now, tz).DateTime;
        var today = DateOnly.FromDateTime(local);
        // Wall-clock comparison in the bakery's zone: "18:00 the day before" means 18:00 on the shop's clock.
        return IsInWindow(date, today) && local < date.AddDays(-1).ToDateTime(cutoff);
    }
}
