using Bakery.Settings;

namespace Bakery.Settings.Tests;

public class SettingsRulesTests
{
    private static SettingsInput Valid() => new("Mill Lane Bakery", "Mill Lane 14, Amsterdam", "020 555 0134",
        "orders@example.com", "Europe/Amsterdam", "weekday-day-month", "24h", "euro-dot", "We delete your details after 30 days.");

    [Fact]
    public void Accepts_complete_details()
    {
        Assert.True(SettingsRules.Validate(Valid()).IsSuccess);
    }

    [Fact]
    public void Accepts_empty_optional_details()
    {
        Assert.True(SettingsRules.Validate(Valid() with { Address = "", Phone = "", SenderEmail = "", PrivacyNotice = "" }).IsSuccess);
    }

    [Theory]
    [InlineData("Europe/Amsterdam")]
    [InlineData("America/New_York")]
    [InlineData("Asia/Kolkata")]
    public void Accepts_any_iana_time_zone(string zone)
    {
        Assert.True(SettingsRules.Validate(Valid() with { TimeZone = zone }).IsSuccess);
    }

    [Theory]
    [InlineData("short-weekday-day-month")]
    [InlineData("day-month-year-slash")]
    [InlineData("day-month-year-dash")]
    public void Accepts_each_listed_date_format(string key)
    {
        Assert.True(SettingsRules.Validate(Valid() with { DateFormat = key }).IsSuccess);
    }

    public static TheoryData<SettingsInput, string> Invalid => new()
    {
        { Valid() with { BakeryName = "  " }, "bakeryName" },
        { Valid() with { BakeryName = new string('x', 81) }, "bakeryName" },
        { Valid() with { SenderEmail = "orders@" }, "senderEmail" },
        { Valid() with { TimeZone = "Mars/Olympus" }, "timeZone" },
        { Valid() with { TimeZone = "" }, "timeZone" },
        { Valid() with { DateFormat = "dddd d MMMM" }, "dateFormat" },
        { Valid() with { TimeFormat = "13h" }, "timeFormat" },
        { Valid() with { PriceFormat = "dollar" }, "priceFormat" },
        { Valid() with { Phone = new string('1', 31) }, "phone" },
        { Valid() with { PrivacyNotice = new string('x', 5001) }, "privacyNotice" },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void Rejects_details_outside_the_rules(SettingsInput input, string field)
    {
        var result = SettingsRules.Validate(input);

        Assert.False(result.IsSuccess);
        Assert.Equal("settings.validation", result.Error!.Code);
        Assert.Contains(field, result.Error.Fields!.Keys);
    }

    [Fact]
    public void Tells_today_and_now_in_the_bakery_time_zone()
    {
        var amsterdam = TimeZoneInfo.FindSystemTimeZoneById("Europe/Amsterdam");

        var clock = BakeryClock.At(new DateTimeOffset(2026, 11, 24, 23, 30, 0, TimeSpan.Zero), amsterdam);

        Assert.Equal(new DateOnly(2026, 11, 25), clock.Today);
        Assert.Equal(new DateTimeOffset(2026, 11, 25, 0, 30, 0, TimeSpan.FromHours(1)), clock.Now);
    }
}
