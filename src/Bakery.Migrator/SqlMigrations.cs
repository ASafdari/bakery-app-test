using System.Globalization;
using System.Text.RegularExpressions;
using Npgsql;

namespace Bakery.Migrator;

/// <summary>One forward-only SQL migration file named <c>NNNN_name.sql</c>.</summary>
public sealed record SqlMigration(int Version, string Name, string Sql);

/// <summary>
/// Plain SQL migrations for a schema that has no EF Core model (the BFF's <c>web_sessions</c>).
/// Forward-only and expand/contract: never edit an applied file, add a new one.
/// </summary>
public static partial class SqlMigrations
{
    public static IReadOnlyList<SqlMigration> Discover(string directory)
    {
        var migrations = new List<SqlMigration>();
        foreach (var path in Directory.EnumerateFiles(directory, "*.sql"))
        {
            var file = Path.GetFileNameWithoutExtension(path);
            var match = FileName().Match(file);
            if (!match.Success)
            {
                throw new InvalidOperationException($"Migration '{file}.sql' must be named NNNN_name.sql.");
            }

            migrations.Add(new SqlMigration(
                int.Parse(match.Groups["version"].Value, CultureInfo.InvariantCulture),
                match.Groups["name"].Value,
                File.ReadAllText(path)));
        }

        var duplicate = migrations.GroupBy(m => m.Version).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"Two migrations share version {duplicate.Key:0000}.");
        }

        return [.. migrations.OrderBy(m => m.Version)];
    }

    /// <summary>
    /// Applies the migrations not yet recorded in <c>{schema}.schema_migrations</c>, each in its own
    /// transaction, under an advisory lock so two migrators can't race.
    /// </summary>
    public static async Task<int> ApplyAsync(NpgsqlDataSource dataSource, string schema, IReadOnlyList<SqlMigration> migrations, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        ArgumentNullException.ThrowIfNull(migrations);
        var table = $"{Quote(schema)}.schema_migrations";

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await Execute(connection, null, "SELECT pg_advisory_lock(hashtext(@schema))", ct, ("schema", schema));
        try
        {
            await Execute(connection, null, $"CREATE SCHEMA IF NOT EXISTS {Quote(schema)}", ct);
            await Execute(connection, null, $"CREATE TABLE IF NOT EXISTS {table} (version int PRIMARY KEY, name text NOT NULL, applied_at timestamptz NOT NULL DEFAULT now())", ct);

            var applied = new HashSet<int>();
            await using (var read = new NpgsqlCommand($"SELECT version FROM {table}", connection))
            await using (var reader = await read.ExecuteReaderAsync(ct))
            {
                while (await reader.ReadAsync(ct))
                {
                    applied.Add(reader.GetInt32(0));
                }
            }

            var count = 0;
            foreach (var migration in migrations.Where(m => !applied.Contains(m.Version)))
            {
                await using var tx = await connection.BeginTransactionAsync(ct);
                await Execute(connection, tx, migration.Sql, ct);
                await Execute(connection, tx, $"INSERT INTO {table} (version, name) VALUES (@version, @name)", ct,
                    ("version", migration.Version), ("name", migration.Name));
                await tx.CommitAsync(ct);
                count++;
            }

            return count;
        }
        finally
        {
            await Execute(connection, null, "SELECT pg_advisory_unlock(hashtext(@schema))", CancellationToken.None, ("schema", schema));
        }
    }

    private static async Task Execute(NpgsqlConnection connection, NpgsqlTransaction? tx, string sql, CancellationToken ct, params (string Name, object Value)[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, connection, tx);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync(ct);
    }

    // Schema names come from code, not input; quoting still guards the identifier.
    private static string Quote(string identifier) => "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

    [GeneratedRegex(@"^(?<version>\d{4})_(?<name>[a-z0-9_]+)$")]
    private static partial Regex FileName();
}
