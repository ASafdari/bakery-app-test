using Bakery.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Api.IntegrationTests;

public sealed class CatalogServiceTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Gives_ordering_the_current_price_limit_and_sale_state()
    {
        await using var db = NewContext();
        var catalog = new CatalogService(db, TimeProvider.System);
        var rye = (await catalog.CreateAsync(new ProductInput("Rye", null, "4.80", 6, true), Ct)).Value!;
        await catalog.UpdateAsync(rye.Id, new ProductInput("Rye", null, "5,10", 4, false), Ct);

        var forOrder = await catalog.GetForOrderAsync([rye.Id, Guid.NewGuid()], Ct);

        Assert.Equal(new ProductForOrder(rye.Id, "Rye", 510, 4, false), Assert.Single(forOrder).Value);
    }

    private CatalogDbContext NewContext() =>
        new(new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(postgres.ConnectionString, CatalogDb.Configure).Options);
}
