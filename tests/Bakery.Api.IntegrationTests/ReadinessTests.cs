using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Bakery.Api.IntegrationTests;

public sealed class ReadinessTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Ready_health_passes_when_postgres_answers()
    {
        await using var factory = new WebApplicationFactory<Bakery.Api.MeResponse>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Bakery", postgres.ConnectionString);
            b.UseSetting("Auth:Authority", "https://keycloak.invalid/realms/bakery");
        });

        var response = await factory.CreateClient().GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
