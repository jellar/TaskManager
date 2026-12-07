using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace TaskManager.UnitTests.ServiceDefaults;

/// <summary>
/// /health/ready is anonymous and opens a SQL connection per call. In Azure it is public, so the result is cached
/// briefly (S-01-09 notes, S-01-04 review): repeated or concurrent calls cannot multiply database load.
/// </summary>
[Trait("Story", "S-01-09")]
[Collection(SerialWebHostTests.Name)]
public sealed class ReadinessCacheTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(HealthStatus.Healthy, HttpStatusCode.OK)]
    [InlineData(HealthStatus.Unhealthy, HttpStatusCode.ServiceUnavailable)]
    public async Task Should_RunReadinessChecksOnce_When_CalledRepeatedlyWithinTheWindow(HealthStatus status, HttpStatusCode expected)
    {
        var check = new CountingCheck(status);
        await using var app = await StartAsync(check);
        using var client = app.GetTestClient();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => GetAsync(client, "/health/ready")));
        var queryBypass = await GetAsync(client, "/health/ready?nocache=1");

        Assert.All(responses, r => Assert.Equal(expected, r));
        Assert.Equal(expected, queryBypass);
        Assert.Equal(1, check.Calls);
    }

    [Fact]
    public async Task Should_NotCacheLiveness()
    {
        var check = new CountingCheck(HealthStatus.Healthy, ServiceDefaultsExtensions.LiveTag);
        await using var app = await StartAsync(check);
        using var client = app.GetTestClient();

        await GetAsync(client, "/health/live");
        await GetAsync(client, "/health/live");

        Assert.Equal(2, check.Calls);
    }

    private static async Task<WebApplication> StartAsync(CountingCheck check)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.AddServiceDefaults();
        builder.Services.AddHealthChecks().AddCheck("probe", check, tags: [check.Tag]);
        var app = builder.Build();
        app.MapDefaultEndpoints();
        await app.StartAsync(Ct);
        return app;
    }

    private static async Task<HttpStatusCode> GetAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), Ct);
        return response.StatusCode;
    }

    private sealed class CountingCheck(HealthStatus status, string tag = ServiceDefaultsExtensions.ReadyTag) : IHealthCheck
    {
        private int _calls;

        public string Tag { get; } = tag;

        public int Calls => Volatile.Read(ref _calls);

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _calls);
            await Task.Delay(50, cancellationToken); // long enough for concurrent callers to overlap
            return new HealthCheckResult(status);
        }
    }
}
