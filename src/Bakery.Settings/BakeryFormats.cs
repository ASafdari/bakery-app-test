namespace Bakery.Settings;

/// <summary>The date, time and price formats the owner can pick (design: Slice 2 rules). Pages format with these keys.</summary>
public static class BakeryFormats
{
    public static IReadOnlyList<string> Dates { get; } =
        ["weekday-day-month", "short-weekday-day-month", "day-month-year-slash", "day-month-year-dash"];

    public static IReadOnlyList<string> Times { get; } = ["24h", "12h"];

    public static IReadOnlyList<string> Prices { get; } = ["euro-dot", "euro-comma", "comma-euro"];
}
