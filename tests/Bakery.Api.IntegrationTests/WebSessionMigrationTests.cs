using Bakery.Migrator;
using Npgsql;

namespace Bakery.Api.IntegrationTests;

public sealed class WebSessionMigrationTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Applies_the_web_session_migrations_once()
    {
        await using var dataSource = NpgsqlDataSource.Create(postgres.ConnectionString);
        var migrations = SqlMigrations.Discover(Path.Combine(RepoRoot(), "web", "migrations"));
        var ct = TestContext.Current.CancellationToken;

        var first = await SqlMigrations.ApplyAsync(dataSource, "web_sessions", migrations, ct);
        var second = await SqlMigrations.ApplyAsync(dataSource, "web_sessions", migrations, ct);

        Assert.Equal(migrations.Count, first);
        Assert.Equal(0, second);
        await using var command = dataSource.CreateCommand("SELECT to_regclass('web_sessions.sessions') IS NOT NULL");
        Assert.True((bool)(await command.ExecuteScalarAsync(ct))!);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Bakery.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Bakery.slnx not found.");
    }
}
