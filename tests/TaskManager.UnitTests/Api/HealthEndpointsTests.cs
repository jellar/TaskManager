using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TaskManager.UnitTests.Api;

[Trait("Story", "S-01-04")]
[Collection(SerialWebHostTests.Name)]
public sealed class HealthEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // Nothing listens on port 1, so the connection is refused quickly.
    private const string UnreachableSql =
        "Server=tcp:127.0.0.1,1;Database=taskmanager;User Id=sa;Password=NotARealPassword1!;Encrypt=False;Connect Timeout=2";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private WebApplicationFactory<Program> Production(string? connectionString = null) =>
        factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production").UseSetting("Stamp:Region", "westeurope");
            if (connectionString is not null)
            {
                b.UseSetting("ConnectionStrings:taskmanager", connectionString);
            }
        });

    [Fact]
    public async Task Should_Return200_When_LivenessIsRequestedInProduction()
    {
        using var app = Production();
        using var client = app.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Should_Return503NamingSql_When_DatabaseIsUnreachable()
    {
        using var app = Production(UnreachableSql);
        using var client = app.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(Ct);
        using var json = JsonDocument.Parse(body);
        Assert.Equal("Unhealthy", json.RootElement.GetProperty("status").GetString());
        Assert.Equal("Unhealthy", json.RootElement.GetProperty("checks").GetProperty("sql").GetString());
        Assert.DoesNotContain("NotARealPassword1!", body, StringComparison.Ordinal);
        Assert.DoesNotContain("127.0.0.1", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Should_Return503_When_DatabaseIsNotConfigured()
    {
        using var app = Production();
        using var client = app.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Should_Return200_When_ReadinessChecksAreHealthy()
    {
        using var app = Production(UnreachableSql).WithWebHostBuilder(b => b.ConfigureTestServices(services =>
            services.Configure<HealthCheckServiceOptions>(o =>
            {
                var sql = o.Registrations.Single(r => r.Name == "sql");
                o.Registrations.Remove(sql);
                o.Registrations.Add(new HealthCheckRegistration("sql", _ => new AlwaysHealthy(), null, sql.Tags));
            })));
        using var client = app.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private sealed class AlwaysHealthy : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
            Task.FromResult(HealthCheckResult.Healthy());
    }
}
