using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using TaskManager.Api.Configuration;

namespace TaskManager.Api.Features.Platform.Ping;

internal sealed record PingResponse(string Status, string Version, string Region);

/// <summary>GET /api/v1/ping — liveness of the API for the SPA and smoke tests (S-01-01).</summary>
internal static class PingEndpoint
{
    public static RouteGroupBuilder MapPing(this RouteGroupBuilder api)
    {
        api.MapGet("/ping", Handle)
            .WithName("Ping")
            .AllowAnonymous();
        return api;
    }

    internal static Ok<PingResponse> Handle(IOptions<StampOptions> stamp) =>
        TypedResults.Ok(new PingResponse("ok", AppVersion.Current, stamp.Value.Region));
}
