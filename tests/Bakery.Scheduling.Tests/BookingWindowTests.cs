using System.Globalization;
using Bakery.Scheduling;

namespace Bakery.Scheduling.Tests;

public class BookingWindowTests
{
    private static readonly TimeZoneInfo Amsterdam = TimeZoneInfo.FindSystemTimeZoneById("Europe/Amsterdam");
    private static readonly TimeOnly Cutoff = new(18, 0);

    // Tuesday 24 November 2026, 10:00 in Amsterdam (UTC+1).
    private static readonly DateTimeOffset Now = new(2026, 11, 24, 9, 0, 0, TimeSpan.Zero);

    private static DateOnly Day(string iso) => DateOnly.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("2026-11-25")] // tomorrow, before today's 18:00 cutoff
    [InlineData("2026-12-01")] // 7 days ahead, the last day offered
    public void Offers_dates_from_tomorrow_to_seven_days_ahead_before_the_cutoff(string date)
    {
        Assert.True(BookingWindow.IsBookable(Day(date), Now, Amsterdam, Cutoff));
    }

    [Theory]
    [InlineData("2026-11-24")] // same day: its cutoff was yesterday 18:00 (AC-005)
    [InlineData("2026-11-23")] // the past
    [InlineData("2026-12-02")] // 8 days ahead (AC-002)
    public void Refuses_today_the_past_and_dates_after_seven_days(string date)
    {
        Assert.False(BookingWindow.IsBookable(Day(date), Now, Amsterdam, Cutoff));
    }

    [Fact]
    public void Closes_tomorrow_at_the_cutoff_in_the_bakery_time_zone()
    {
        var tomorrow = new DateOnly(2026, 11, 25);
        var justBefore = new DateTimeOffset(2026, 11, 24, 16, 59, 59, TimeSpan.Zero); // 17:59:59 in Amsterdam
        var atCutoff = new DateTimeOffset(2026, 11, 24, 17, 0, 0, TimeSpan.Zero); // 18:00 in Amsterdam

        Assert.True(BookingWindow.IsBookable(tomorrow, justBefore, Amsterdam, Cutoff));
        Assert.False(BookingWindow.IsBookable(tomorrow, atCutoff, Amsterdam, Cutoff));
    }

    [Fact]
    public void Uses_the_bakery_date_not_the_utc_date()
    {
        // 23:30 UTC on the 24th is already 00:30 on the 25th in Amsterdam: the 25th is today, so not bookable.
        var lateEvening = new DateTimeOffset(2026, 11, 24, 23, 30, 0, TimeSpan.Zero);

        Assert.False(BookingWindow.IsBookable(new DateOnly(2026, 11, 25), lateEvening, Amsterdam, Cutoff));
        Assert.True(BookingWindow.IsBookable(new DateOnly(2026, 12, 2), lateEvening, Amsterdam, Cutoff));
    }

    [Theory]
    [InlineData("2026-11-24", true)]
    [InlineData("2026-12-01", true)]
    [InlineData("2026-11-23", false)]
    [InlineData("2026-12-02", false)]
    public void Knows_which_dates_customers_may_look_at(string date, bool inWindow)
    {
        Assert.Equal(inWindow, BookingWindow.IsInWindow(Day(date), new DateOnly(2026, 11, 24)));
    }

    [Fact]
    public void Closes_at_the_jump_when_the_cutoff_falls_in_the_spring_forward_gap()
    {
        // Amsterdam skips 02:00-03:00 on 29 March 2026; a 02:30 cutoff for the 30th never shows on the clock.
        var gapCutoff = new TimeOnly(2, 30);
        var beforeJump = new DateTimeOffset(2026, 3, 29, 0, 59, 59, TimeSpan.Zero); // 01:59:59 CET
        var afterJump = new DateTimeOffset(2026, 3, 29, 1, 0, 0, TimeSpan.Zero); // 03:00 CEST

        Assert.True(BookingWindow.IsBookable(new DateOnly(2026, 3, 30), beforeJump, Amsterdam, gapCutoff));
        Assert.False(BookingWindow.IsBookable(new DateOnly(2026, 3, 30), afterJump, Amsterdam, gapCutoff));
    }

    [Fact]
    public void Closes_at_the_first_of_two_cutoffs_when_clocks_fall_back()
    {
        // Amsterdam shows 02:00-03:00 twice on 25 October 2026; the cutoff for the 26th is the first 02:30.
        var repeatedCutoff = new TimeOnly(2, 30);
        var firstPass = new DateTimeOffset(2026, 10, 25, 0, 30, 0, TimeSpan.Zero); // 02:30 CEST
        var justBefore = new DateTimeOffset(2026, 10, 25, 0, 29, 59, TimeSpan.Zero); // 02:29:59 CEST

        Assert.True(BookingWindow.IsBookable(new DateOnly(2026, 10, 26), justBefore, Amsterdam, repeatedCutoff));
        Assert.False(BookingWindow.IsBookable(new DateOnly(2026, 10, 26), firstPass, Amsterdam, repeatedCutoff));
    }
}
