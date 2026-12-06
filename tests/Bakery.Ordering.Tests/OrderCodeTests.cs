using System.Security.Cryptography;
using Bakery.Ordering;

namespace Bakery.Ordering.Tests;

public class OrderCodeTests
{
    [Fact]
    public void Is_four_characters_without_letters_and_digits_people_mix_up()
    {
        using var rng = RandomNumberGenerator.Create();

        var codes = Enumerable.Range(0, 2000).Select(_ => OrderCode.New(rng)).ToList();

        Assert.All(codes, c => Assert.Matches("^[A-HJ-NP-Z2-9]{4}$", c));
    }

    [Fact]
    public void Draws_from_the_whole_alphabet()
    {
        using var rng = RandomNumberGenerator.Create();

        var seen = Enumerable.Range(0, 2000).SelectMany(_ => OrderCode.New(rng)).Distinct().Count();

        Assert.Equal(OrderCode.Alphabet.Length, seen);
    }
}
