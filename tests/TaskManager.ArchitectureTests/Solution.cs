using System.Reflection;

namespace TaskManager.ArchitectureTests;

/// <summary>Locates the repository and loads the production assemblies by name.</summary>
internal static class Solution
{
    public const string Api = "TaskManager.Api";
    public const string Worker = "TaskManager.Worker";
    public const string Infrastructure = "TaskManager.Infrastructure";
    public const string Domain = "TaskManager.Domain";
    public const string ServiceDefaults = "TaskManager.ServiceDefaults";
    public const string AppHost = "TaskManager.AppHost";
    public const string Migrator = "TaskManager.Migrator";

    public static Assembly Load(string name) => Assembly.Load(new AssemblyName(name));

    public static IReadOnlyList<Assembly> ProductionAssemblies { get; } =
        [Load(Api), Load(Worker), Load(Infrastructure), Load(Domain), Load(ServiceDefaults)];

    public static string Root { get; } = FindRoot();

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "global.json")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root (global.json) not found.");
    }
}
