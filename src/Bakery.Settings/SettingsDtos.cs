namespace Bakery.Settings;

public sealed record SettingsInput(string BakeryName, string Address, string Phone, string SenderEmail, string TimeZone,
    string DateFormat, string TimeFormat, string PriceFormat, string PrivacyNotice);

/// <summary>Everything the owner set on Bakery details (AC-026).</summary>
public sealed record SettingsDto(string BakeryName, string Address, string Phone, string SenderEmail, string TimeZone,
    string DateFormat, string TimeFormat, string PriceFormat, string PrivacyNotice);

/// <summary>What customer pages may show: the settings without the sender address.</summary>
public sealed record PublicSettingsDto(string BakeryName, string Address, string Phone, string TimeZone,
    string DateFormat, string TimeFormat, string PriceFormat, string PrivacyNotice);

/// <summary>The bakery's time zone, and today and now in it.</summary>
public sealed record BakeryClock(TimeZoneInfo Zone, DateOnly Today, DateTimeOffset Now)
{
    internal static BakeryClock At(DateTimeOffset utcNow, TimeZoneInfo zone)
    {
        var now = TimeZoneInfo.ConvertTime(utcNow, zone);
        return new BakeryClock(zone, DateOnly.FromDateTime(now.DateTime), now);
    }
}
