using Bakery.Ordering;

namespace Bakery.Ordering.Tests;

public class OrderTokenTests
{
    [Fact]
    public void Carries_256_random_bits_in_a_url_safe_string()
    {
        var token = OrderToken.New();

        Assert.Matches("^[A-Za-z0-9_-]{43}$", token.Value);
        Assert.NotEqual(OrderToken.New().Value, token.Value);
    }

    [Fact]
    public void Stores_only_a_hash_that_matches_the_same_token()
    {
        var token = OrderToken.New();

        Assert.Equal(32, token.Hash.Length);
        Assert.NotEqual(token.Value, Convert.ToBase64String(token.Hash));
        Assert.True(OrderToken.Matches(token.Value, token.Hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-the-token")]
    [InlineData("%%%")]
    public void Refuses_any_other_value(string other)
    {
        var token = OrderToken.New();

        Assert.False(OrderToken.Matches(other, token.Hash));
    }
}
