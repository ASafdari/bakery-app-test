using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Bakery.Ordering;

/// <summary>A 256-bit link token (design, Security): the link carries <see cref="Value"/>, the database only <see cref="Hash"/>.</summary>
public sealed record OrderToken(string Value, byte[] Hash)
{
    public static OrderToken New()
    {
        var value = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return new OrderToken(value, HashOf(value));
    }

    /// <summary>Compares in constant time, so a wrong token can't be found byte by byte.</summary>
    public static bool Matches(string value, byte[] hash)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(hash);
        return CryptographicOperations.FixedTimeEquals(HashOf(value), hash);
    }

    private static byte[] HashOf(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
