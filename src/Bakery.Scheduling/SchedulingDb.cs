using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace Bakery.Scheduling;

/// <summary>Shared Npgsql settings for the API and the migrator.</summary>
public static class SchedulingDb
{
    public static void Configure(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("__ef_migrations_history", SchedulingDbContext.Schema);
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without the API host. Never connects.</summary>
internal sealed class SchedulingDesignTimeFactory : IDesignTimeDbContextFactory<SchedulingDbContext>
{
    public SchedulingDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SchedulingDbContext>()
            .UseNpgsql("Host=design-time-only", SchedulingDb.Configure).Options);
}
