using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace Bakery.Ordering;

/// <summary>Shared Npgsql settings for the API and the migrator.</summary>
public static class OrderingDb
{
    public static void Configure(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("__ef_migrations_history", OrderingDbContext.Schema);
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without the API host. Never connects.</summary>
internal sealed class OrderingDesignTimeFactory : IDesignTimeDbContextFactory<OrderingDbContext>
{
    public OrderingDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<OrderingDbContext>()
            .UseNpgsql("Host=design-time-only", OrderingDb.Configure).Options);
}
