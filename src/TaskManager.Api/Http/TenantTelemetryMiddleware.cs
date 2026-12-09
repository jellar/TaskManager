using System.Diagnostics;
using TaskManager.Infrastructure.Telemetry;

namespace TaskManager.Api.Http;

/// <summary>
/// Adds <c>tenant.id</c> to the request span and a <c>TenantId</c> log scope when the request has a tenant (S-01-10).
/// The accessor is resolved per request, so PRD-02 can register a scoped one; it must then run after authentication.
/// </summary>
internal sealed class TenantTelemetryMiddleware(RequestDelegate next, ILogger<TenantTelemetryMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, ITenantIdAccessor tenants)
    {
        using (TenantTelemetry.Enrich(tenants.TenantId, Activity.Current, logger))
        {
            await next(context);
        }
    }
}
