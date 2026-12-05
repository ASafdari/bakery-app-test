using System.Net.Mail;
using Bakery.SharedKernel;

namespace Bakery.Settings;

/// <summary>Checks the owner's bakery details (AC-026). Rules: design, Slice 2.</summary>
internal static class SettingsRules
{
    public const int NameMaxLength = 80;
    public const int AddressMaxLength = 200;
    public const int PhoneMaxLength = 30;
    public const int EmailMaxLength = 254;
    public const int PrivacyNoticeMaxLength = 5000;

    public static Result<SettingsInput> Validate(SettingsInput input)
    {
        var fields = new Dictionary<string, string[]>();
        var clean = new SettingsInput(
            Trim(input.BakeryName), Trim(input.Address), Trim(input.Phone), Trim(input.SenderEmail), Trim(input.TimeZone),
            input.DateFormat ?? "", input.TimeFormat ?? "", input.PriceFormat ?? "", Trim(input.PrivacyNotice));

        if (clean.BakeryName.Length == 0)
        {
            fields["bakeryName"] = ["Enter the bakery's name."];
        }

        MaxLength(fields, "bakeryName", clean.BakeryName, NameMaxLength);
        MaxLength(fields, "address", clean.Address, AddressMaxLength);
        MaxLength(fields, "phone", clean.Phone, PhoneMaxLength);
        MaxLength(fields, "privacyNotice", clean.PrivacyNotice, PrivacyNoticeMaxLength);

        if (clean.SenderEmail.Length > 0 && !IsEmail(clean.SenderEmail))
        {
            fields["senderEmail"] = ["Enter a full email address, like orders@example.com."];
        }

        if (!IsTimeZone(clean.TimeZone))
        {
            fields["timeZone"] = ["Choose a time zone from the list."];
        }

        OneOf(fields, "dateFormat", clean.DateFormat, BakeryFormats.Dates);
        OneOf(fields, "timeFormat", clean.TimeFormat, BakeryFormats.Times);
        OneOf(fields, "priceFormat", clean.PriceFormat, BakeryFormats.Prices);

        return fields.Count > 0
            ? Result<SettingsInput>.Fail(new Error("settings.validation", "Check the highlighted fields.", ErrorKind.Validation, fields))
            : Result<SettingsInput>.Ok(clean);
    }

    private static string Trim(string? value) => value?.Trim() ?? "";

    private static void MaxLength(Dictionary<string, string[]> fields, string field, string value, int max)
    {
        if (value.Length > max && !fields.ContainsKey(field))
        {
            fields[field] = [$"Use {max} characters or fewer."];
        }
    }

    private static void OneOf(Dictionary<string, string[]> fields, string field, string value, IReadOnlyList<string> allowed)
    {
        if (!allowed.Contains(value))
        {
            fields[field] = ["Choose one of the listed formats."];
        }
    }

    private static bool IsEmail(string value) =>
        value.Length <= EmailMaxLength && MailAddress.TryCreate(value, out var address) && address.Address == value
        && address.Host.Contains('.', StringComparison.Ordinal);

    private static bool IsTimeZone(string id) =>
        id.Length > 0 && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) && zone.HasIanaId;
}
