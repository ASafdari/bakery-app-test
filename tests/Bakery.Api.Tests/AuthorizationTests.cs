using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Bakery.Api.Tests;

public sealed class AuthorizationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Uri Me = new("/api/me", UriKind.Relative);

    [Fact]
    public async Task Rejects_a_request_without_a_token()
    {
        var response = await factory.CreateClient().GetAsync(Me, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Returns_the_callers_permissions_from_the_token()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFactory.Token("shop-1", "counter.read", "counter.write"));

        var me = await client.GetFromJsonAsync<MeResponse>(Me, TestContext.Current.CancellationToken);

        Assert.NotNull(me);
        Assert.Equal("shop-1", me.Subject);
        Assert.Equal(["counter.read", "counter.write"], me.Permissions);
    }

    [Theory]
    [InlineData(ApiFactory.Issuer, "some-other-api")]
    [InlineData("https://elsewhere.test/realms/bakery", ApiFactory.Audience)]
    public async Task Rejects_a_token_for_another_audience_or_issuer(string issuer, string audience)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFactory.TokenFrom(issuer, audience, "shop-1", "counter.read"));

        var response = await client.GetAsync(Me, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed record MeResponse(string Subject, string[] Permissions);
}
