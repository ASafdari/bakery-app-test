using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Bakery.Ordering;

/// <summary>
/// A 256-bit link token (design, Security; shape from slice 5's program design): the link carries the token,
/// the database only its SHA-256. Used for the confirmation link now and the cancel link in slice 5.
/// </summary>
public static class LinkToken
{
    public static (string Token, byte[] Hash) New()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return (token, Hash(token));
    }

    public static byte[] Hash(string token)
    {
        ArgumentNullException.ThrowIfNull(token);
        return SHA256.HashData(Encoding.UTF8.GetBytes(token));
    }

    /// <summary>Compares in constant time, so a wrong token can't be found byte by byte.</summary>
    public static bool Matches(string token, byte[] hash)
    {
        ArgumentNullException.ThrowIfNull(hash);
        return CryptographicOperations.FixedTimeEquals(Hash(token), hash);
    }
}
