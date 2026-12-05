using Bakery.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Migrator;

/// <summary>Applies every module's EF Core migrations, one schema at a time. Expand/contract only.</summary>
public static class ModuleMigrations
{
    public static async Task ApplyAsync(string connectionString, CancellationToken ct)
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(connectionString, CatalogDb.Configure).Options;
        await using var catalog = new CatalogDbContext(options);
        await catalog.Database.MigrateAsync(ct);
    }
}
