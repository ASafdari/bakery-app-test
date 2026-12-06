using System.Security.Cryptography;

namespace Bakery.Ordering;

/// <summary>The short code customers show at the counter: 4 characters, without 0/O and 1/I.</summary>
public static class OrderCode
{
    public const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public const int Length = 4;

    public static string New(RandomNumberGenerator rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        Span<byte> bytes = stackalloc byte[Length];
        rng.GetBytes(bytes);
        Span<char> chars = stackalloc char[Length];
        for (var i = 0; i < Length; i++)
        {
            // 256 is a multiple of the 32-letter alphabet, so every letter is equally likely.
            chars[i] = Alphabet[bytes[i] % Alphabet.Length];
        }

        return new string(chars);
    }
}
