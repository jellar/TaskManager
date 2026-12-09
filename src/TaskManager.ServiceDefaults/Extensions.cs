using System.Text.Json;
using Azure.Identity;
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Microsoft.Extensions.Hosting;

/// <summary>
/// Common host defaults for TaskManager services: OpenTelemetry, health checks, service discovery
/// and HTTP resilience. Based on the Aspire service-defaults template, adapted so health endpoints
/// exist in every environment (Container Apps probes) and expose names and status only.
/// </summary>
public static class ServiceDefaultsExtensions
{
    public const string LivePath = "/health/live";
    public const string ReadyPath = "/health/ready";
    public const string LiveTag = "live";
    public const string ReadyTag = "ready";

    /// <summary>How long a readiness result is reused (S-01-09).</summary>
    public static readonly TimeSpan ReadinessCacheDuration = TimeSpan.FromSeconds(5);

    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.ConfigureOpenTelemetry();
        builder.Services.AddHealthChecks().AddCheck("self", () => HealthCheckResult.Healthy(), [LiveTag]);
        builder.Services.AddOutputCache(options =>
            options.AddPolicy(ReadinessCachePolicy.Name, new ReadinessCachePolicy(ReadinessCacheDuration)));
        builder.Services.AddServiceDiscovery();
        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            http.AddStandardResilienceHandler();
            http.AddServiceDiscovery();
        });
        return builder;
    }

    public static TBuilder ConfigureOpenTelemetry<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation())
            .WithTracing(tracing => tracing
                .AddSource(builder.Environment.ApplicationName)
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = context => !context.Request.Path.StartsWithSegments("/health"))
                .AddHttpClientInstrumentation());

        // Local: Aspire sets the OTLP endpoint (dashboard). Azure: the stamp sets the App Insights connection string.
        // service.name comes from OTEL_SERVICE_NAME (taskmanager-api / taskmanager-worker in Azure, S-01-10).
        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            builder.Services.AddOpenTelemetry().UseOtlpExporter();
        }

        if (!string.IsNullOrWhiteSpace(builder.Configuration[AppInsightsConnectionStringKey]))
        {
            var connectionString = builder.Configuration[AppInsightsConnectionStringKey];
            var credential = CreateTelemetryCredential(builder.Configuration["AZURE_CLIENT_ID"]);
            builder.Services.AddOpenTelemetry().UseAzureMonitorExporter(options =>
            {
                options.ConnectionString = connectionString;
                // App Insights accepts Entra-authenticated telemetry only (local auth is off in the stamp).
                options.Credential = credential;
                // Live Metrics streams request and exception samples to another endpoint; not needed (S-01-10).
                options.EnableLiveMetrics = false;
                // Every request is exported: the 5xx alert and the workbook count requests (S-01-10 AC4).
                options.TracesPerSecond = null;
                options.SamplingRatio = 1.0F;
            });
        }

        return builder;
    }

    /// <summary>Configuration key the stamp sets on the API and Worker container apps (S-01-10).</summary>
    public const string AppInsightsConnectionStringKey = "APPLICATIONINSIGHTS_CONNECTION_STRING";

    /// <summary>
    /// The container app's user-assigned identity (AZURE_CLIENT_ID); without it, no credential, so App Insights with
    /// local auth disabled rejects the telemetry instead of the app silently probing other credential sources.
    /// </summary>
    internal static ManagedIdentityCredential? CreateTelemetryCredential(string? clientId) =>
        string.IsNullOrWhiteSpace(clientId)
            ? null
            : new ManagedIdentityCredential(ManagedIdentityId.FromUserAssignedClientId(clientId));

    /// <summary>
    /// Maps /health/live (process up) and /health/ready (dependencies tagged "ready") in all environments.
    /// Responses contain check names and status only, never exception text or connection details.
    /// Readiness is cached for <see cref="ReadinessCacheDuration"/> because it is anonymous and reaches the database.
    /// </summary>
    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.UseOutputCache();

        app.MapHealthChecks(LivePath, new HealthCheckOptions
        {
            Predicate = r => r.Tags.Contains(LiveTag),
            ResponseWriter = WriteMinimalResponseAsync,
        }).AllowAnonymous().DisableHttpMetrics();

        app.MapHealthChecks(ReadyPath, new HealthCheckOptions
        {
            Predicate = r => r.Tags.Contains(ReadyTag),
            ResponseWriter = WriteMinimalResponseAsync,
        }).AllowAnonymous().DisableHttpMetrics().CacheOutput(ReadinessCachePolicy.Name);

        return app;
    }

    private static Task WriteMinimalResponseAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        var body = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(e => e.Key, e => e.Value.Status.ToString(), StringComparer.Ordinal),
        };
        return context.Response.WriteAsync(JsonSerializer.Serialize(body), context.RequestAborted);
    }
}
