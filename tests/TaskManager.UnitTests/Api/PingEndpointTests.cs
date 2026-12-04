using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace TaskManager.UnitTests.Api;

[Trait("Story", "S-01-01")]
[Collection(SerialWebHostTests.Name)]
public sealed class PingEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Uri PingUri = new("/api/v1/ping", UriKind.Relative);

    private sealed record PingResponseDto(string Status, string Version, string Region);

    [Fact]
    public async Task Should_Return200WithStatusOk_When_PingRequested()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(PingUri, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PingResponseDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(body);
        Assert.Equal("ok", body.Status);
        Assert.False(string.IsNullOrWhiteSpace(body.Version));
    }

    [Fact]
    public async Task Should_OmitBuildMetadata_When_ReportingVersion()
    {
        using var client = factory.CreateClient();

        var body = await client.GetFromJsonAsync<PingResponseDto>(PingUri, TestContext.Current.CancellationToken);

        Assert.NotNull(body);
        Assert.DoesNotContain("+", body.Version, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Should_ReturnConfiguredRegion_When_StampRegionIsSet()
    {
        using var configured = factory.WithWebHostBuilder(b => b.UseSetting("Stamp:Region", "westeurope"));
        using var client = configured.CreateClient();

        var body = await client.GetFromJsonAsync<PingResponseDto>(PingUri, TestContext.Current.CancellationToken);

        Assert.Equal("westeurope", body?.Region);
    }

    [Fact]
    public void Should_FailStartup_When_StampRegionIsMissing()
    {
        using var misconfigured = factory.WithWebHostBuilder(b => b.UseSetting("Stamp:Region", ""));

        var exception = Record.Exception(() => misconfigured.CreateClient());

        Assert.IsType<OptionsValidationException>(exception);
    }

    [Fact]
    public void Should_FailStartup_When_StampRegionIsNotConfiguredOutsideDevelopment()
    {
        // The "local" default lives only in appsettings.Development.json.
        using var production = factory.WithWebHostBuilder(b => b.UseEnvironment("Production"));

        var exception = Record.Exception(() => production.CreateClient());

        Assert.IsType<OptionsValidationException>(exception);
    }

    [Fact]
    public async Task Should_Return400_When_HostHeaderIsNotAllowedOutsideDevelopment()
    {
        using var production = factory.WithWebHostBuilder(b => b
            .UseEnvironment("Production")
            .UseSetting("Stamp:Region", "westeurope"));
        using var client = production.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, PingUri);
        request.Headers.Host = "evil.example";

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Should_Return200_When_HostHeaderIsAllowedOutsideDevelopment()
    {
        using var production = factory.WithWebHostBuilder(b => b
            .UseEnvironment("Production")
            .UseSetting("Stamp:Region", "westeurope"));
        using var client = production.CreateClient();

        using var response = await client.GetAsync(PingUri, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
