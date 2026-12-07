using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using OpenTelemetry.Trace;
using TaskManager.Infrastructure.Telemetry;

namespace TaskManager.UnitTests.Api;

/// <summary>
/// S-01-10 AC2 and AC3 through the real API pipeline (Production settings): tenant enrichment of request spans and log
/// scopes, and no personal data from URLs, headers or bodies in logs or spans.
/// </summary>
[Trait("Story", "S-01-10")]
[Collection(SerialWebHostTests.Name)]
public sealed partial class TelemetryPrivacyTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Guid TenantA = Guid.Parse("a0000000-0000-0000-0000-00000000000a");
    private static readonly Uri PingUri = new("/api/v1/ping", UriKind.Relative);

    // Personal data and secrets a request could carry. None of these may reach a log record or a span.
    private const string Email = "jane.doe@example.com";
    private const string Token = "eyJhbGciOiJub25lIn0.secret-token-value";
    private const string CookieValue = "session-cookie-secret";
    private const string BodyText = "Jane Doe private note";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Should_TagRequestSpanAndLogScopeWithTenant_When_RequestHasTenant()
    {
        using var host = Host(new FixedTenant(TenantA), out var spans);
        using var client = host.CreateClient();

        using var _ = await client.GetAsync(PingUri, Ct);
        using var __ = await client.GetAsync(new Uri("/__log", UriKind.Relative), Ct);

        var ping = await WaitForSpanAsync(spans, "/api/v1/ping");
        Assert.Equal(TenantA.ToString(), ping.GetTagItem(TenantTelemetry.TagName));
        var record = Assert.Single(host.Services.GetFakeLogCollector().GetSnapshot(), r => r.Message == "inside request");
        Assert.Contains(ScopeValues(record), kv => kv.Key == TenantTelemetry.ScopeKey && Equals(kv.Value, TenantA.ToString()));
    }

    [Fact]
    public async Task Should_NotTagTenant_When_RequestHasNoTenant()
    {
        using var host = Host(tenant: null, out var spans);
        using var client = host.CreateClient();

        using var _ = await client.GetAsync(PingUri, Ct);

        var ping = await WaitForSpanAsync(spans, "/api/v1/ping");
        Assert.Null(ping.GetTagItem(TenantTelemetry.TagName));
    }

    [Fact]
    public async Task Should_KeepPersonalDataOutOfLogsAndSpans_When_RequestsCarryIt()
    {
        using var host = Host(new FixedTenant(TenantA), out var spans);
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        client.DefaultRequestHeaders.Add("Cookie", $"session={CookieValue}");
        client.DefaultRequestHeaders.Add("X-User-Email", Email);
        var query = $"?email={Uri.EscapeDataString(Email)}&note={Uri.EscapeDataString(BodyText)}";

        using var ok = await client.GetAsync(new Uri($"/api/v1/ping{query}", UriKind.Relative), Ct);
        using var echoed = await client.PostAsJsonAsync(new Uri("/api/v1/ping/echo", UriKind.Relative), new { message = $"{BodyText} {Email}" }, Ct);
        using var invalid = await client.PostAsJsonAsync(new Uri("/api/v1/ping/echo", UriKind.Relative), new { message = new string('x', 201) + Email }, Ct);
        using var failed = await client.GetAsync(new Uri($"/__throw{query}", UriKind.Relative), Ct);
        await WaitForSpanAsync(spans, "/__throw");

        var records = host.Services.GetFakeLogCollector().GetSnapshot();
        Assert.Contains(records, r => r.Level == LogLevel.Error); // the collector saw the failure, so it was listening
        foreach (var record in records)
        {
            var logged = string.Join('\n', [
                record.Message,
                record.Exception?.ToString(),
                .. (record.StructuredState ?? []).Select(kv => $"{kv.Key}={kv.Value}"),
                .. ScopeValues(record).Select(kv => $"{kv.Key}={kv.Value}"),
            ]);
            AssertNoPersonalData(logged, $"log {record.Category}");
        }

        foreach (var span in Snapshot(spans))
        {
            var tagged = string.Join('\n', span.TagObjects.Select(t => $"{t.Key}={t.Value}"));
            AssertNoPersonalData($"{span.DisplayName}\n{tagged}", $"span {span.DisplayName}");
        }
    }

    private static void AssertNoPersonalData(string text, string where)
    {
        foreach (var value in new[] { Email, Uri.EscapeDataString(Email), "jane.doe", Token, CookieValue, BodyText, Uri.EscapeDataString(BodyText) })
        {
            Assert.False(text.Contains(value, StringComparison.OrdinalIgnoreCase), $"{where} contains '{value}':\n{text}");
        }
    }

    /// <summary>Production settings, fake log collector, in-memory span exporter, and two test-only routes.</summary>
    private WebApplicationFactory<Program> Host(ITenantIdAccessor? tenant, out List<Activity> spans)
    {
        var exported = new List<Activity>();
        spans = exported;
        return factory.WithWebHostBuilder(b => b
            .UseEnvironment("Production")
            .UseSetting("Stamp:Region", "northeurope")
            .ConfigureLogging(logging => logging.AddFakeLogging())
            .ConfigureServices(s =>
            {
                s.ConfigureOpenTelemetryTracerProvider(t => t.AddInMemoryExporter(exported));
                s.AddTransient<IStartupFilter, TestRoutes>();
                if (tenant is not null)
                {
                    s.AddSingleton(tenant);
                }
            }));
    }

    private static IEnumerable<KeyValuePair<string, object?>> ScopeValues(FakeLogRecord record) =>
        record.Scopes.OfType<IEnumerable<KeyValuePair<string, object?>>>().SelectMany(s => s);

    private static async Task<Activity> WaitForSpanAsync(List<Activity> spans, string path)
    {
        // The server span ends just after the client receives the response.
        for (var i = 0; i < 100; i++)
        {
            if (Snapshot(spans).FirstOrDefault(a => a.GetTagItem("url.path") as string == path) is { } span)
            {
                return span;
            }

            await Task.Delay(20, Ct);
        }

        throw new InvalidOperationException($"No span for {path}");
    }

    private static List<Activity> Snapshot(List<Activity> spans)
    {
        lock (spans)
        {
            return [.. spans];
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "inside request")]
    private static partial void LogInsideRequest(ILogger logger);

    /// <summary>Routes added after the app's middleware, so they run inside its scopes like a real endpoint.</summary>
    private sealed class TestRoutes : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Map("/__log", a => a.Run(context =>
            {
                var logger = context.RequestServices.GetRequiredService<ILogger<TestRoutes>>();
                LogInsideRequest(logger);
                return Task.CompletedTask;
            }));
            app.Map("/__throw", a => a.Run(_ => throw new InvalidOperationException("failure without request data")));
        };
    }

    private sealed class FixedTenant(Guid id) : ITenantIdAccessor
    {
        public Guid? TenantId => id;
    }
}
