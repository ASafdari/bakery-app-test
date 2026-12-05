using Bakery.Migrator;
using Testcontainers.PostgreSql;

namespace Bakery.Api.IntegrationTests;

/// <summary>One real Postgres per test class (testing rules: no in-memory stand-ins).</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.7-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        // The roles deploy/postgres/init.sh creates in production.
        await _container.ExecScriptAsync("CREATE ROLE bakery_web LOGIN; CREATE ROLE bakery_api LOGIN;");
        await ModuleMigrations.ApplyAsync(ConnectionString, CancellationToken.None);
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
