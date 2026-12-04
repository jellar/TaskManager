using System.Text.Json;

namespace TaskManager.UnitTests.Repository;

[Trait("Story", "S-01-04")]
public sealed class ConfigurationHygieneTests
{
    [Fact]
    public void Should_NotCommitConnectionStrings_In_AnyAppSettingsFile()
    {
        var root = RepoRoot();
        var files = Directory.EnumerateFiles(Path.Combine(root, "src"), "appsettings*.json", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                     && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(files);
        var offenders = files.Where(f =>
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(f));
            return doc.RootElement.TryGetProperty("ConnectionStrings", out _);
        }).Select(f => Path.GetRelativePath(root, f));
        Assert.Empty(offenders);
    }

    [Theory]
    [InlineData("TaskManager.Api")]
    [InlineData("TaskManager.Worker")]
    public void Should_NotRunInGlobalizationInvariantMode_Because_SqlClientRequiresIcu(string app)
    {
        // Microsoft.Data.SqlClient throws "Globalization Invariant Mode is not supported" (found in S-01-04).
        var path = Path.Combine(AppContext.BaseDirectory, $"{app}.runtimeconfig.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));

        var options = doc.RootElement.GetProperty("runtimeOptions");
        var invariant = options.TryGetProperty("configProperties", out var props)
            && props.TryGetProperty("System.Globalization.Invariant", out var value)
            && value.GetBoolean();
        Assert.False(invariant, $"{app} must not enable InvariantGlobalization");
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "global.json")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
