using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace TaskManager.UnitTests.Api;

[Trait("Story", "S-01-01")]
public sealed class PingEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private sealed record PingResponseDto(string Status, string Version, string Region);

    [Fact]
    public async Task Should_Return200WithStatusOk_When_PingRequested()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/ping", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PingResponseDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(body);
        Assert.Equal("ok", body.Status);
        Assert.False(string.IsNullOrWhiteSpace(body.Version));
    }

    [Fact]
    public async Task Should_ReturnConfiguredRegion_When_StampRegionIsSet()
    {
        using var configured = factory.WithWebHostBuilder(b => b.UseSetting("Stamp:Region", "westeurope"));
        using var client = configured.CreateClient();

        var body = await client.GetFromJsonAsync<PingResponseDto>(new Uri("/api/v1/ping", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal("westeurope", body?.Region);
    }

    [Fact]
    public void Should_FailStartup_When_StampRegionIsMissing()
    {
        using var misconfigured = factory.WithWebHostBuilder(b => b.UseSetting("Stamp:Region", ""));

        var exception = Record.Exception(() => misconfigured.CreateClient());

        Assert.IsType<OptionsValidationException>(exception);
    }
}
