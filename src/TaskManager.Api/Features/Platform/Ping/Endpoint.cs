namespace TaskManager.Api.Features.Platform.Ping;

/// <summary>GET /api/v1/ping — liveness of the API for the SPA and smoke tests (S-01-01).</summary>
internal static class PingEndpoint
{
    public static void Map(IEndpointRouteBuilder api) =>
        api.MapGet("/ping", PingHandler.Handle)
            .WithName("Ping")
            .WithSummary("API liveness, version and stamp region")
            .AllowAnonymous();
}
