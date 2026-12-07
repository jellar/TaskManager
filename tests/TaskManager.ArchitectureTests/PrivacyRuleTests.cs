using System.Text.RegularExpressions;

namespace TaskManager.ArchitectureTests;

/// <summary>
/// S-01-10 AC3: no HTTP request/response logging middleware, which writes headers, query strings and bodies (personal data,
/// tokens) to logs. Request telemetry comes from OpenTelemetry spans (method, route, status, duration) instead.
/// </summary>
[Trait("Story", "S-01-10")]
public sealed partial class PrivacyRuleTests
{
    [Fact]
    public void Should_NotUseHttpOrW3CLogging_InProductionCode()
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
            $"HTTP/W3C logging writes request data (personal data, tokens) to logs (S-01-10). Found at: {string.Join(", ", offenders)}");
    }

    [GeneratedRegex(@"(^|[^\w])(Add|Use)(HttpLogging|W3CLogging)\s*[<(]", RegexOptions.CultureInvariant)]
    private static partial Regex HttpLoggingCall();
}
