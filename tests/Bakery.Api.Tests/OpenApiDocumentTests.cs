namespace Bakery.Api.Tests;

public sealed class OpenApiDocumentTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // The web app generates its typed client from this file, so it must match the code.
    // Run with UPDATE_OPENAPI=1 to rewrite it after an intended API change.
    [Fact]
    public async Task Committed_openapi_document_matches_the_code()
    {
        var actual = await factory.CreateClient().GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken);
        var path = Path.Combine(RepoRoot(), "src", "Bakery.Api", "openapi.json");

        if (Environment.GetEnvironmentVariable("UPDATE_OPENAPI") == "1")
        {
            await File.WriteAllTextAsync(path, actual + "\n", TestContext.Current.CancellationToken);
        }

        var committed = File.Exists(path) ? await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken) : "";
        Assert.Equal(committed.TrimEnd(), actual.TrimEnd());
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Bakery.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Bakery.slnx not found above the test output.");
    }
}
