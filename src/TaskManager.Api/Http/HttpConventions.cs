using System.Diagnostics;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace TaskManager.Api.Http;

/// <summary>Cross-cutting HTTP conventions for every endpoint (src/CLAUDE.md, design PRD-01 §3).</summary>
internal static class HttpConventions
{
    public const string SpaCorsPolicy = "spa";

    public static IServiceCollection AddHttpConventions(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = ctx =>
        {
            ctx.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier;
            if (CorrelationIdMiddleware.Get(ctx.HttpContext) is { } correlationId)
            {
                ctx.ProblemDetails.Extensions["correlationId"] = correlationId;
            }
        });

        // Origins come from configuration (Cors:AllowedOrigins) and are read when options are built,
        // so per-stamp settings and test overrides apply. No wildcard, no credentials (PRD-02 revisits).
        services.AddCors();
        services.AddOptions<CorsOptions>().Configure<IConfiguration>((options, configuration) =>
        {
            var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            options.AddPolicy(SpaCorsPolicy, policy => policy
                .WithOrigins(origins)
                .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
                .WithHeaders("Content-Type", "Authorization", "If-Match", CorrelationIdMiddleware.HeaderName)
                .WithExposedHeaders(CorrelationIdMiddleware.HeaderName, "ETag"));
        });

        // OpenAPI 3.0 so the Angular client generator can consume it (design decision 2).
        // Keep in sync with --openapi-version in TaskManager.Api.csproj (build-time document).
        services.AddOpenApi(options =>
        {
            options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = "TaskManager API";
                return Task.CompletedTask;
            });
        });
        return services;
    }

    public static WebApplication UseHttpConventions(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        // PRD-02: authentication goes before this, so the tenant is known when the span and log scope are enriched.
        // That also puts it after UseExceptionHandler, whose unhandled-exception log would then lose the TenantId
        // scope; keep the exception handler inside the enrichment (or tag the exception log) when moving it.
        app.UseMiddleware<TenantTelemetryMiddleware>();
        // CORS before the exception handler so error responses stay readable by the SPA.
        app.UseCors(SpaCorsPolicy);
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        return app;
    }
}
