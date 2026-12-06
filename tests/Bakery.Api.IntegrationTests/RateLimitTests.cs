using System.Net;
using System.Net.Http.Json;

namespace Bakery.Api.IntegrationTests;

/// <summary>Design Q2: 10 orders per 10 minutes per customer address, which the BFF forwards.</summary>
public sealed class RateLimitTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IDisposable
{
    private static readonly Uri Orders = new("/api/orders", UriKind.Relative);
    private readonly ApiHost _api = new(postgres.ConnectionString, new FixedTime(Shop.Morning));
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Refuses_the_eleventh_order_from_one_address_but_not_from_another()
    {
        await Shop.SetWeek(_api, Shop.Week(), Ct);
        var order = Shop.Order(await Shop.AddBread(_api, Ct));
        var customer = Shop.Customer(_api, "203.0.113.50");
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(HttpStatusCode.Created, (await customer.PostAsJsonAsync(Orders, order, Json.Options, Ct)).StatusCode);
        }

        var eleventh = await customer.PostAsJsonAsync(Orders, order, Json.Options, Ct);
        var someoneElse = await Shop.Customer(_api, "203.0.113.51").PostAsJsonAsync(Orders, order, Json.Options, Ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, eleventh.StatusCode);
        Assert.Equal(HttpStatusCode.Created, someoneElse.StatusCode);
    }

    public void Dispose() => _api.Dispose();
}
