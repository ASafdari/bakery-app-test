using System.Text.Json;

namespace Bakery.Migrator.Tests;

/// <summary>
/// The migrator container must carry every shared framework the migrator needs. It references the module
/// projects, whose ASP.NET Core framework reference flows through to it, so a plain dotnet/runtime image
/// fails at start ("Framework 'Microsoft.AspNetCore.App' … No frameworks were found").
/// </summary>
public class RuntimeImageTests
{
    private static readonly Dictionary<string, string> ImageFor = new()
    {
        ["Microsoft.NETCore.App"] = "mcr.microsoft.com/dotnet/runtime",
        ["Microsoft.AspNetCore.App"] = "mcr.microsoft.com/dotnet/aspnet",
    };

    [Fact]
    public void Runs_on_an_image_with_every_framework_the_migrator_needs()
    {
        var needed = Frameworks(Path.Combine(AppContext.BaseDirectory, "Bakery.Migrator.runtimeconfig.json"));
        // The aspnet image also contains the .NET runtime, so it covers both.
        var image = needed.Contains("Microsoft.AspNetCore.App") ? ImageFor["Microsoft.AspNetCore.App"] : ImageFor["Microsoft.NETCore.App"];

        Assert.StartsWith(image + ":", RuntimeImage(Path.Combine(RepoRoot(), "src", "Bakery.Migrator", "Dockerfile")), StringComparison.Ordinal);
    }

    private static HashSet<string> Frameworks(string runtimeConfig)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(runtimeConfig));
        return json.RootElement.GetProperty("runtimeOptions").GetProperty("frameworks").EnumerateArray()
            .Select(f => f.GetProperty("name").GetString() ?? "").ToHashSet();
    }

    /// <summary>The image of the Dockerfile's last stage: what the container runs on.</summary>
    private static string RuntimeImage(string dockerfile) =>
        File.ReadLines(dockerfile).Last(l => l.StartsWith("FROM ", StringComparison.Ordinal)).Split(' ')[1];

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
