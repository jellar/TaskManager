using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace TaskManager.Infrastructure.Telemetry;

/// <summary>Adds the current tenant to traces and logs (S-01-10, design PRD-01 §6 Observability).</summary>
public static class TenantTelemetry
{
    /// <summary>Span attribute (App Insights: customDimensions["tenant.id"]).</summary>
    public const string TagName = "tenant.id";

    /// <summary>Log scope key (src/CLAUDE.md: logs include TenantId).</summary>
    public const string ScopeKey = "TenantId";

    /// <summary>Registers <see cref="NullTenantIdAccessor"/> unless a real accessor is already registered.</summary>
    public static IServiceCollection AddTenantTelemetry(this IServiceCollection services)
    {
        services.TryAddSingleton<ITenantIdAccessor>(NullTenantIdAccessor.Instance);
        return services;
    }

    /// <summary>
    /// Tags <paramref name="activity"/> with the tenant and opens a log scope carrying it. Returns <see langword="null"/>
    /// (no tag, no scope) when there is no tenant.
    /// </summary>
    public static IDisposable? Enrich(Guid? tenantId, Activity? activity, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        if (tenantId is not { } id)
        {
            return null;
        }

        var value = id.ToString();
        activity?.SetTag(TagName, value);
        return logger.BeginScope(new Dictionary<string, object?> { [ScopeKey] = value });
    }
}
