using System.Globalization;
using System.Text.RegularExpressions;
using Bakery.SharedKernel;

namespace Bakery.Catalog;

/// <summary>Parses an owner-entered price in euros, with a comma or a dot as the decimal separator (AC-027).</summary>
public static partial class PriceParser
{
    /// <summary>The highest price the admin accepts: €9,999.99.</summary>
    public const int MaxCents = 999_999;

    public static Result<int> ParseCents(string input)
    {
        var match = Price().Match(input?.Trim() ?? "");
        if (!match.Success)
        {
            return Invalid("Use digits with a comma or dot, like 4,80.");
        }

        var euros = int.Parse(match.Groups["euros"].Value, CultureInfo.InvariantCulture);
        var fraction = match.Groups["cents"].Value.PadRight(2, '0');
        var cents = (euros * 100) + int.Parse(fraction.Length == 0 ? "0" : fraction, CultureInfo.InvariantCulture);
        return cents switch
        {
            0 => Invalid("Enter a price above 0."),
            > MaxCents => Invalid("Enter a price up to 9999,99."),
            _ => Result<int>.Ok(cents),
        };
    }

    private static Result<int> Invalid(string message) =>
        Result<int>.Fail(new Error("catalog.validation", message, ErrorKind.Validation,
            new Dictionary<string, string[]> { ["price"] = [message] }));

    // ASCII digits only: .NET's \d also matches other scripts' digits, which int.Parse then rejects.
    // Up to 5 euro digits keeps the multiplication far from int overflow; MaxCents is checked after.
    [GeneratedRegex(@"^(?<euros>[0-9]{1,5})(?:[.,](?<cents>[0-9]{1,2}))?$")]
    private static partial Regex Price();
}
