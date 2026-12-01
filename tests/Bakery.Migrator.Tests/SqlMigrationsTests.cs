using Bakery.Migrator;

namespace Bakery.Migrator.Tests;

public sealed class SqlMigrationsTests : IDisposable
{
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("migrations-");

    [Fact]
    public void Discovers_migrations_in_version_order()
    {
        Write("0002_add_index.sql", "CREATE INDEX i ON t (c);");
        Write("0001_create_table.sql", "CREATE TABLE t (c int);");
        Write("0010_later.sql", "SELECT 1;");

        var migrations = SqlMigrations.Discover(_dir.FullName);

        Assert.Equal([1, 2, 10], migrations.Select(m => m.Version));
        Assert.Equal("create_table", migrations[0].Name);
        Assert.Equal("CREATE TABLE t (c int);", migrations[0].Sql);
    }

    [Fact]
    public void Rejects_two_migrations_with_the_same_version()
    {
        Write("0001_one.sql", "SELECT 1;");
        Write("0001_two.sql", "SELECT 2;");

        var ex = Assert.Throws<InvalidOperationException>(() => SqlMigrations.Discover(_dir.FullName));

        Assert.Contains("0001", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("create_table.sql")]
    [InlineData("01a_bad.sql")]
    public void Rejects_a_file_without_a_numeric_version_prefix(string fileName)
    {
        Write(fileName, "SELECT 1;");

        Assert.Throws<InvalidOperationException>(() => SqlMigrations.Discover(_dir.FullName));
    }

    [Fact]
    public void Ignores_files_that_are_not_sql()
    {
        Write("0001_create.sql", "SELECT 1;");
        Write("README.md", "notes");

        Assert.Single(SqlMigrations.Discover(_dir.FullName));
    }

    private void Write(string name, string content) => File.WriteAllText(Path.Combine(_dir.FullName, name), content);

    public void Dispose() => _dir.Delete(recursive: true);
}
