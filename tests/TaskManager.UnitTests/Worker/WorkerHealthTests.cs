extern alias worker;

using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskManager.UnitTests.Worker;

[Trait("Story", "S-01-04")]
[Collection(SerialWebHostTests.Name)]
public sealed class WorkerHealthTests(WebApplicationFactory<worker::Program> factory)
    : IClassFixture<WebApplicationFactory<worker::Program>>
{
    [Fact]
    public async Task Should_ExposeLiveAndReadyEndpoints_When_RunningOutsideDevelopment()
    {
        using var app = factory.WithWebHostBuilder(b => b.UseEnvironment("Production"));
        using var client = app.CreateClient();

        using var live = await client.GetAsync(new Uri("/health/live", UriKind.Relative), TestContext.Current.CancellationToken);
        using var ready = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        // No database configured in this test, so readiness reports 503 rather than 404.
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
    }
}
