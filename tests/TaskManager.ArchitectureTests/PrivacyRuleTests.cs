using System.Text.Json;
using System.Text.RegularExpressions;

namespace TaskManager.ArchitectureTests;

/// <summary>
/// S-01-10 AC3: no HTTP request/response logging middleware, which writes headers, query strings and bodies (personal data,
/// tokens) to logs. Request telemetry comes from OpenTelemetry spans (method, route, status, duration) instead.
/// </summary>
[Trait("Story", "S-01-10")]
public sealed partial class PrivacyRuleTests
{
    private static readonly string[] QuietLevels = ["Warning", "Error", "Critical", "None"];

    [Fact]
    public void Should_NotUseHttpOrSensitiveDataLogging_InProductionCode()
    {
        var files = Directory.EnumerateFiles(Path.Combine(Solution.Root, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Solution.Root, path).Replace('\\', '/'))
            .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
            .ToList();
        Assert.Contains("src/TaskManager.Api/Program.cs", files); // guard against a vacuous pass

        var offenders = files
            .SelectMany(path => File.ReadLines(Path.Combine(Solution.Root, path))
                .Select((line, index) => (path, line, number: index + 1)))
            .Where(x => !x.line.TrimStart().StartsWith("//", StringComparison.Ordinal) && HttpLoggingCall().IsMatch(x.line))
            .Select(x => $"{x.path}:{x.number}")
            .ToList();

        Assert.True(offenders.Count == 0,
            $"HTTP/W3C logging and EF sensitive-data logging write request data (personal data, tokens) to logs (S-01-10). Found at: {string.Join(", ", offenders)}");
    }

    /// <summary>
    /// Framework categories that write full URLs at Information: ASP.NET Core hosting ("Request starting … ?email=…") and
    /// HttpClient (outbound paths). Every appsettings file of a service keeps them at Warning or above.
    /// </summary>
    [Theory]
    [InlineData("TaskManager.Api", "Microsoft.AspNetCore")]
    [InlineData("TaskManager.Api", "System.Net.Http.HttpClient")]
    [InlineData("TaskManager.Worker", "Microsoft.AspNetCore")]
    [InlineData("TaskManager.Worker", "System.Net.Http.HttpClient")]
    public void Should_KeepUrlLoggingCategoriesAtWarning_InEveryAppSettingsFile(string project, string category)
    {
        var files = Directory.GetFiles(Path.Combine(Solution.Root, "src", project), "appsettings*.json");
        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            using var json = JsonDocument.Parse(File.ReadAllText(file));
            var levels = json.RootElement.GetProperty("Logging").GetProperty("LogLevel");
            Assert.True(levels.TryGetProperty(category, out var level), $"{Path.GetFileName(file)} ({project}) must set {category}");
            Assert.Contains(level.GetString(), QuietLevels);
        }
    }

    [GeneratedRegex(@"(^|[^\w])((Add|Use)(HttpLogging|W3CLogging)|EnableSensitiveDataLogging)\s*[<(]", RegexOptions.CultureInvariant)]
    private static partial Regex HttpLoggingCall();
}
