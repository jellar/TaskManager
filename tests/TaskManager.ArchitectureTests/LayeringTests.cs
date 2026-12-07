using System.Xml.Linq;
using NetArchTest.Rules;

namespace TaskManager.ArchitectureTests;

/// <summary>Dependency rules from docs/architecture/architecture.md (ADR-0001), S-01-06 AC1.</summary>
[Trait("Story", "S-01-06")]
public sealed class LayeringTests
{
    // Allowed project references per src project. The compiler drops unused references from
    // metadata, so this csproj check catches a forbidden reference before any code uses it.
    private static readonly Dictionary<string, string[]> AllowedProjectReferences = new(StringComparer.Ordinal)
    {
        [Solution.Domain] = [],
        [Solution.Infrastructure] = [Solution.Domain],
        [Solution.ServiceDefaults] = [],
        [Solution.Api] = [Solution.Domain, Solution.Infrastructure, Solution.ServiceDefaults],
        [Solution.Worker] = [Solution.Domain, Solution.Infrastructure, Solution.ServiceDefaults],
        [Solution.AppHost] = [], // runs projects by path (AddDotnetProject), never references them
        [Solution.Migrator] = [Solution.Domain, Solution.Infrastructure], // deploy-time step (S-01-09); no app code
    };

    public static TheoryData<string> SourceProjects => [.. AllowedProjectReferences.Keys];

    [Theory]
    [MemberData(nameof(SourceProjects))]
    public void Should_OnlyReferenceAllowedProjects(string project)
    {
        var csproj = Path.Combine(Solution.Root, "src", project, $"{project}.csproj");
        // Include only: Update/Remove items do not add references.
        var references = XDocument.Load(csproj).Descendants("ProjectReference")
            .Select(r => r.Attribute("Include")?.Value)
            .OfType<string>()
            .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')))
            .ToList();

        var forbidden = references.Except(AllowedProjectReferences[project], StringComparer.Ordinal).ToList();
        Assert.True(forbidden.Count == 0, $"{project} must not reference: {string.Join(", ", forbidden)}");
    }

    [Fact]
    public void Should_HaveAnAllowListEntry_ForEverySourceProject()
    {
        var projects = Directory.GetDirectories(Path.Combine(Solution.Root, "src"))
            .Select(Path.GetFileName)
            .Where(name => File.Exists(Path.Combine(Solution.Root, "src", name!, $"{name}.csproj")));

        Assert.All(projects, p => Assert.True(AllowedProjectReferences.ContainsKey(p!), $"Add {p} to the allow-list."));
    }

    [Fact]
    public void Domain_Should_NotDependOnOtherLayersOrEfCore() =>
        AssertNoDependency(Solution.Domain,
            Solution.Infrastructure, Solution.Api, Solution.Worker, Solution.ServiceDefaults, "Microsoft.EntityFrameworkCore");

    [Fact]
    public void Infrastructure_Should_NotDependOnApiOrWorker() =>
        AssertNoDependency(Solution.Infrastructure, Solution.Api, Solution.Worker);

    [Fact]
    public void Api_Should_NotDependOnWorker() => AssertNoDependency(Solution.Api, Solution.Worker);

    [Fact]
    public void Worker_Should_NotDependOnApi() => AssertNoDependency(Solution.Worker, Solution.Api);

    private static void AssertNoDependency(string assembly, params string[] forbidden)
    {
        var result = Types.InAssembly(Solution.Load(assembly)).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();

        Assert.True(result.IsSuccessful,
            $"{assembly} types depend on {string.Join(", ", forbidden)}: {string.Join(", ", result.FailingTypes.Select(t => t.FullName))}");
    }
}
