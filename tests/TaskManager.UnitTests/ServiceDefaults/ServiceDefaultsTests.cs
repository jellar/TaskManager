using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Trace;

namespace TaskManager.UnitTests.ServiceDefaults;

/// <summary>S-01-04 AC2: OpenTelemetry and HTTP resilience come from AddServiceDefaults().</summary>
[Trait("Story", "S-01-04")]
[Collection(SerialWebHostTests.Name)]
public sealed class ServiceDefaultsTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Should_RetryTransientFailures_For_EveryHttpClient()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.AddServiceDefaults();
        var handler = new FailOnceHandler();
        builder.Services.AddHttpClient("probe").ConfigurePrimaryHttpMessageHandler(() => handler);
        using var host = builder.Build();

        using var client = host.Services.GetRequiredService<IHttpClientFactory>().CreateClient("probe");
        using var response = await client.GetAsync(new Uri("http://downstream.test/"), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, handler.Calls);
    }

    [Theory]
    [InlineData("http://localhost:4317", true)]
    [InlineData(null, false)]
    public void Should_RegisterOtlpExporter_OnlyWhenEndpointIsConfigured(string? endpoint, bool expected)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] = endpoint;

        builder.AddServiceDefaults();

        var hasOtlp = builder.Services.Any(d =>
            (d.ServiceType.FullName ?? string.Empty).Contains("Otlp", StringComparison.Ordinal) ||
            (d.ImplementationType?.FullName ?? string.Empty).Contains("Otlp", StringComparison.Ordinal));
        Assert.Equal(expected, hasOtlp);
    }

    [Fact]
    public async Task Should_TraceApiRequests_But_Not_HealthProbes()
    {
        var exported = new List<Activity>();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.ConfigureOpenTelemetryTracerProvider(t => t.AddInMemoryExporter(exported))));
        using var client = factory.CreateClient();

        using var _ = await client.GetAsync(new Uri("/health/live", UriKind.Relative), Ct);
        using var __ = await client.GetAsync(new Uri("/api/v1/ping", UriKind.Relative), Ct);
        // The server-side activity ends just after the client receives the response.
        for (var i = 0; i < 100 && !Snapshot(exported).Any(a => Path(a) == "/api/v1/ping"); i++)
        {
            await Task.Delay(20, Ct);
        }

        var paths = Snapshot(exported).Select(Path).ToList();
        Assert.Contains("/api/v1/ping", paths);
        Assert.DoesNotContain(paths, p => p is not null && p.StartsWith("/health", StringComparison.Ordinal));
    }

    private static string? Path(Activity activity) => activity.GetTagItem("url.path") as string;

    private static List<Activity> Snapshot(List<Activity> exported)
    {
        lock (exported)
        {
            return [.. exported];
        }
    }

    private sealed class FailOnceHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(Calls == 1 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK));
        }
    }
}
