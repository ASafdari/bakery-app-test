using Bakery.Catalog;
using Bakery.Ordering;
using Bakery.Scheduling;
using Bakery.Settings;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Migrator;

/// <summary>Applies every module's EF Core migrations, one schema at a time. Expand/contract only.</summary>
public static class ModuleMigrations
{
    public static async Task ApplyAsync(string connectionString, CancellationToken ct)
    {
        await using (var catalog = new CatalogDbContext(Options<CatalogDbContext>(connectionString, CatalogDb.Configure)))
        {
            await catalog.Database.MigrateAsync(ct);
        }

        await using (var settings = new SettingsDbContext(Options<SettingsDbContext>(connectionString, SettingsDb.Configure)))
        {
            await settings.Database.MigrateAsync(ct);
        }

        await using (var scheduling = new SchedulingDbContext(Options<SchedulingDbContext>(connectionString, SchedulingDb.Configure)))
        {
            await scheduling.Database.MigrateAsync(ct);
        }

        await using var ordering = new OrderingDbContext(Options<OrderingDbContext>(connectionString, OrderingDb.Configure));
        await ordering.Database.MigrateAsync(ct);
    }

    private static DbContextOptions<T> Options<T>(
        string connectionString, Action<Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder> configure)
        where T : DbContext =>
        new DbContextOptionsBuilder<T>().UseNpgsql(connectionString, configure).Options;
}
