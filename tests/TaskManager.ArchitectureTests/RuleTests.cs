using System.Text.RegularExpressions;
using NetArchTest.Rules;

namespace TaskManager.ArchitectureTests;

/// <summary>CLAUDE.md architecture rules 2 and 3 (S-01-06 AC2, AC3, AC5).</summary>
[Trait("Story", "S-01-06")]
public sealed partial class RuleTests
{
    private const string AiNamespace = "TaskManager.Infrastructure.Ai";
    private const string AdminFolder = "src/TaskManager.Infrastructure/Admin/";

    [Fact]
    public void Should_UseOpenAiSdk_OnlyInInfrastructureAi()
    {
        var result = Types.InAssemblies(Solution.ProductionAssemblies)
            // Exact namespace or its children: a prefix match would also exempt e.g. ".AiScratch".
            .That().DoNotResideInNamespaceMatching($"^{Regex.Escape(AiNamespace)}(\\..+)?$")
            .ShouldNot().HaveDependencyOnAny("Azure.AI.OpenAI", "OpenAI")
            .GetResult();

        Assert.True(result.IsSuccessful,
            $"AI calls go through AiGateway in {AiNamespace} (ADR-0005). Offending types: {string.Join(", ", result.FailingTypes.Select(t => t.FullName))}");
    }

    [Fact]
    public void Should_CallIgnoreQueryFilters_OnlyInInfrastructureAdmin()
    {
        var files = Directory.EnumerateFiles(Path.Combine(Solution.Root, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Solution.Root, path).Replace('\\', '/'))
            .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
            .ToList();
        // Guard against a vacuous pass (wrong root, empty scan): this rule protects tenant isolation.
        Assert.Contains("src/TaskManager.Api/Program.cs", files);

        var offenders = files
            .Where(path => !path.StartsWith(AdminFolder, StringComparison.Ordinal))
            .SelectMany(path => File.ReadLines(Path.Combine(Solution.Root, path))
                .Select((line, index) => (path, line, number: index + 1)))
            .Where(x => !IsComment(x.line) && IgnoreQueryFiltersCall().IsMatch(x.line))
            .Select(x => $"{x.path}:{x.number}")
            .ToList();

        Assert.True(offenders.Count == 0,
            $"IgnoreQueryFilters() bypasses tenant isolation and is only allowed under {AdminFolder}. Found at: {string.Join(", ", offenders)}");
    }

    [Fact(Skip = "enabled in S-02-01, when the first tenant-owned entities and ITenantOwned exist")]
    public void Should_ImplementITenantOwned_ForEveryTenantEntity()
    {
        // S-02-01: every entity in TaskManager.Domain that carries a TenantId implements ITenantOwned,
        // and every ITenantOwned entity is covered by a global query filter.
    }

    private static bool IsComment(string line)
    {
        var trimmed = line.TrimStart();
        return trimmed.StartsWith("//", StringComparison.Ordinal) || trimmed.StartsWith('*');
    }

    // Matches the extension call (q.IgnoreQueryFilters()) and the static form
    // (EntityFrameworkQueryableExtensions.IgnoreQueryFilters(q)).
    [GeneratedRegex(@"(^|[^\w])IgnoreQueryFilters\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex IgnoreQueryFiltersCall();
}
