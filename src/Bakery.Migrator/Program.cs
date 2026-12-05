using Bakery.Migrator;
using Npgsql;

// Applies every schema's migrations, then exits. Runs before the API starts (compose: service_completed_successfully).
var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Bakery")
    ?? throw new InvalidOperationException("ConnectionStrings__Bakery is not set.");
var webMigrations = Environment.GetEnvironmentVariable("WEB_MIGRATIONS_DIR") ?? "/migrations/web";

await ModuleMigrations.ApplyAsync(connectionString, CancellationToken.None);
Console.WriteLine("Module schemas migrated.");

await using var dataSource = NpgsqlDataSource.Create(connectionString);
var applied = await SqlMigrations.ApplyAsync(dataSource, "web_sessions", SqlMigrations.Discover(webMigrations), CancellationToken.None);
Console.WriteLine($"web_sessions: {applied} migration(s) applied.");
return 0;
