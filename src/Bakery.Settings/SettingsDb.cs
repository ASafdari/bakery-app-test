using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace Bakery.Settings;

/// <summary>Shared Npgsql settings for the API and the migrator.</summary>
public static class SettingsDb
{
    public static void Configure(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("__ef_migrations_history", SettingsDbContext.Schema);
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without the API host. Never connects.</summary>
internal sealed class SettingsDesignTimeFactory : IDesignTimeDbContextFactory<SettingsDbContext>
{
    public SettingsDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SettingsDbContext>()
            .UseNpgsql("Host=design-time-only", SettingsDb.Configure).Options);
}
