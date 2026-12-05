using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace Bakery.Catalog;

/// <summary>Shared Npgsql settings for the API and the migrator.</summary>
public static class CatalogDb
{
    public static void Configure(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("__ef_migrations_history", CatalogDbContext.Schema);
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without the API host. Never connects.</summary>
internal sealed class CatalogDesignTimeFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql("Host=design-time-only", CatalogDb.Configure).Options);
}
