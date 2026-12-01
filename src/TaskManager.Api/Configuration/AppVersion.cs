using System.Reflection;

namespace TaskManager.Api.Configuration;

internal static class AppVersion
{
    /// <summary>
    /// Product version without SemVer build metadata (the "+&lt;commit sha&gt;" suffix the SDK adds),
    /// so anonymous callers cannot map the running build to a commit.
    /// </summary>
    public static string Current { get; } = WithoutBuildMetadata(
        typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? typeof(AppVersion).Assembly.GetName().Version?.ToString()
        ?? "unknown");

    internal static string WithoutBuildMetadata(string version)
    {
        var plus = version.IndexOf('+', StringComparison.Ordinal);
        return plus < 0 ? version : version[..plus];
    }
}
