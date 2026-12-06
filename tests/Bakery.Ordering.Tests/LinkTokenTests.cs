using Bakery.Ordering;

namespace Bakery.Ordering.Tests;

public class LinkTokenTests
{
    [Fact]
    public void Carries_256_random_bits_in_a_url_safe_string()
    {
        var (token, _) = LinkToken.New();

        Assert.Matches("^[A-Za-z0-9_-]{43}$", token);
        Assert.NotEqual(LinkToken.New().Token, token);
    }

    [Fact]
    public void Stores_only_the_sha256_of_the_token()
    {
        var (token, hash) = LinkToken.New();

        Assert.Equal(32, hash.Length);
        Assert.Equal(hash, LinkToken.Hash(token));
        Assert.True(LinkToken.Matches(token, hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-the-token")]
    [InlineData("%%%")]
    public void Refuses_any_other_value(string other)
    {
        var (_, hash) = LinkToken.New();

        Assert.False(LinkToken.Matches(other, hash));
    }
}
