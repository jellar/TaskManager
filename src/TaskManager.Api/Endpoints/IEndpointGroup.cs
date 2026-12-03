using System.Reflection;

namespace TaskManager.Api.Endpoints;

/// <summary>
/// One implementation per feature area maps that area's use-case endpoints (src/CLAUDE.md).
/// Implementations are discovered by <see cref="EndpointGroupExtensions.MapEndpointGroups"/>.
/// </summary>
internal interface IEndpointGroup
{
    void Map(IEndpointRouteBuilder api);
}

internal static class EndpointGroupExtensions
{
    /// <summary>Maps every <see cref="IEndpointGroup"/> in <paramref name="assembly"/> onto <paramref name="api"/>.</summary>
    public static IEndpointRouteBuilder MapEndpointGroups(this IEndpointRouteBuilder api, Assembly assembly)
    {
        var groups = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IEndpointGroup).IsAssignableFrom(t))
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .Select(t => (IEndpointGroup)Activator.CreateInstance(t)!);

        foreach (var group in groups)
        {
            group.Map(api);
        }

        return api;
    }
}
