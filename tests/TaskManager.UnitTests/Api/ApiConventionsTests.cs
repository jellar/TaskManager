using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace TaskManager.UnitTests.Api;

[Trait("Story", "S-01-02")]
[Collection(SerialWebHostTests.Name)]
public sealed class ApiConventionsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string CorrelationHeader = "X-Correlation-ID";
    private static readonly Uri PingUri = new("/api/v1/ping", UriKind.Relative);
    private static readonly Uri EchoUri = new("/api/v1/ping/echo", UriKind.Relative);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Production-like host with a terminal middleware that throws for /__throw.</summary>
    private WebApplicationFactory<Program> Production() => factory.WithWebHostBuilder(b => b
        .UseEnvironment("Production")
        .UseSetting("Stamp:Region", "westeurope")
        .ConfigureServices(s => s.AddTransient<IStartupFilter, ThrowingEndpointFilter>()));

    // --- AC2: problem+json -------------------------------------------------------------

    [Fact]
    public async Task Should_ReturnProblemJson404WithTraceId_When_RouteIsUnknown()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/nope", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = await ReadJsonAsync(response);
        Assert.Equal(404, problem.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(problem.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Should_ReturnProblemJsonWithoutStackTrace_When_UnhandledExceptionOutsideDevelopment()
    {
        using var production = Production();
        using var client = production.CreateClient();

        using var response = await client.GetAsync(new Uri("/__throw", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("secret-internal-detail", body, StringComparison.Ordinal);
        Assert.DoesNotContain("ThrowingEndpointFilter", body, StringComparison.Ordinal);
        Assert.Contains("traceId", body, StringComparison.Ordinal);
    }

    // --- AC3: validation ---------------------------------------------------------------

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task Should_Return400ValidationProblem_When_EchoMessageIsMissing(string? message)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(EchoUri, new { message }, Ct);

        await AssertValidationProblemForMessageAsync(response);
    }

    [Fact]
    public async Task Should_Return400ValidationProblem_When_EchoMessageIsTooLong()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(EchoUri, new { message = new string('x', 201) }, Ct);

        await AssertValidationProblemForMessageAsync(response);
    }

    [Fact]
    public async Task Should_EchoMessage_When_RequestIsValid()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(EchoUri, new { message = "hello" }, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await ReadJsonAsync(response);
        Assert.Equal("hello", body.RootElement.GetProperty("message").GetString());
    }

    // --- AC4: OpenAPI ------------------------------------------------------------------

    [Fact]
    public async Task Should_ServeOpenApi30DocumentListingPingOperations()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = await ReadJsonAsync(response);
        Assert.StartsWith("3.0", doc.RootElement.GetProperty("openapi").GetString(), StringComparison.Ordinal);
        var paths = doc.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/v1/ping", out _));
        Assert.True(paths.TryGetProperty("/api/v1/ping/echo", out _));
    }

    [Fact]
    public void Should_WriteOpenApiDocumentToSourceTree_When_Built()
    {
        var file = Path.Combine(RepoRoot(), "src", "TaskManager.Api", "openapi", "v1.json");

        Assert.True(File.Exists(file), $"Expected build-time OpenAPI document at {file}");
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        Assert.StartsWith("3.0", doc.RootElement.GetProperty("openapi").GetString(), StringComparison.Ordinal);
        Assert.True(doc.RootElement.GetProperty("paths").TryGetProperty("/api/v1/ping/echo", out _));
    }

    // --- AC5: correlation IDs ----------------------------------------------------------

    [Fact]
    public async Task Should_EchoCorrelationId_When_ClientSendsValidId()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, PingUri);
        request.Headers.Add(CorrelationHeader, "abc-123");

        using var response = await client.SendAsync(request, Ct);

        Assert.Equal("abc-123", Assert.Single(response.Headers.GetValues(CorrelationHeader)));
    }

    [Fact]
    public async Task Should_GenerateCorrelationId_When_ClientSendsNone()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(PingUri, Ct);

        var id = Assert.Single(response.Headers.GetValues(CorrelationHeader));
        Assert.True(Guid.TryParse(id, out _), $"Expected a GUID, got '{id}'");
    }

    [Theory]
    [InlineData("has spaces")]
    [InlineData("semi;colon")]
    [InlineData("toolong-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task Should_ReplaceCorrelationId_When_ClientSendsInvalidId(string invalid)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, PingUri);
        request.Headers.TryAddWithoutValidation(CorrelationHeader, invalid);

        using var response = await client.SendAsync(request, Ct);

        var id = Assert.Single(response.Headers.GetValues(CorrelationHeader));
        Assert.NotEqual(invalid, id);
        Assert.True(Guid.TryParse(id, out _));
    }

    [Fact]
    public async Task Should_IncludeCorrelationIdInProblemDetails()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/v1/nope", UriKind.Relative));
        request.Headers.Add(CorrelationHeader, "corr-42");

        using var response = await client.SendAsync(request, Ct);

        using var problem = await ReadJsonAsync(response);
        Assert.Equal("corr-42", problem.RootElement.GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task Should_AddCorrelationIdToLogScope()
    {
        var collector = new FakeLogCollector();
        using var logged = factory.WithWebHostBuilder(b => b.ConfigureLogging(l => l
            .AddProvider(new FakeLoggerProvider(collector))
            .AddFilter<FakeLoggerProvider>(null, LogLevel.Debug)));
        using var client = logged.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, PingUri);
        request.Headers.Add(CorrelationHeader, "scope-7");

        using var _ = await client.SendAsync(request, Ct);

        Assert.Contains(collector.GetSnapshot(), r => r.Scopes.Any(s =>
            s is IEnumerable<KeyValuePair<string, object?>> kv && kv.Any(p => p.Key == "CorrelationId" && Equals(p.Value, "scope-7"))));
    }

    // --- CORS (design §3) --------------------------------------------------------------

    [Fact]
    public async Task Should_AllowCors_When_OriginIsConfigured()
    {
        using var cors = Production().WithWebHostBuilder(b => b.UseSetting("Cors:AllowedOrigins:0", "https://app.example.test"));
        using var client = cors.CreateClient();

        using var response = await client.SendAsync(Preflight("https://app.example.test"), Ct);

        Assert.Equal("https://app.example.test", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task Should_NotAllowCors_When_OriginIsNotConfigured()
    {
        using var cors = Production().WithWebHostBuilder(b => b.UseSetting("Cors:AllowedOrigins:0", "https://app.example.test"));
        using var client = cors.CreateClient();

        using var response = await client.SendAsync(Preflight("https://evil.example"), Ct);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Should_KeepCorsHeaders_When_RequestFailsWith500()
    {
        using var cors = Production().WithWebHostBuilder(b => b.UseSetting("Cors:AllowedOrigins:0", "https://app.example.test"));
        using var client = cors.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/__throw", UriKind.Relative));
        request.Headers.Add("Origin", "https://app.example.test");

        using var response = await client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("https://app.example.test", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.True(response.Headers.Contains(CorrelationHeader));
    }

    [Theory]
    [InlineData("abc-123", true)]
    [InlineData("abc\n", false)]
    [InlineData("abc\r\n", false)]
    [InlineData("", false)]
    public void Should_AcceptOnlyStrictCorrelationIds(string candidate, bool expected)
    {
        Assert.Equal(expected, TaskManager.Api.Http.CorrelationIdMiddleware.IsValid(candidate));
    }

    // --- helpers -----------------------------------------------------------------------

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, PingUri);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        return request;
    }

    private static async Task AssertValidationProblemForMessageAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = await ReadJsonAsync(response);
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("message", out var errors));
        Assert.True(errors.GetArrayLength() > 0);
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(Ct), cancellationToken: Ct);

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "global.json")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root (global.json) not found.");
    }

    private sealed class ThrowingEndpointFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Map("/__throw", a => a.Run(_ => throw new InvalidOperationException("secret-internal-detail")));
        };
    }
}
