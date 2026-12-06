using System.Net.Mail;

namespace Bakery.SharedKernel;

/// <summary>The one email check every module uses: a full address with a dotted host, as people type it.</summary>
public static class EmailAddresses
{
    public const int MaxLength = 254;

    public static bool IsValid(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Length <= MaxLength && MailAddress.TryCreate(value, out var address) && address.Address == value
            && address.Host.Contains('.', StringComparison.Ordinal);
    }
}
