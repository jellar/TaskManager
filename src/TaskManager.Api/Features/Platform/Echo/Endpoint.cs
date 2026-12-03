using TaskManager.Api.Endpoints;

namespace TaskManager.Api.Features.Platform.Echo;

/// <summary>
/// POST /api/v1/ping/echo — reference slice for request validation (S-01-02).
/// Remove once PRD-03 provides real validated endpoints.
/// </summary>
internal static class EchoEndpoint
{
    public static void Map(IEndpointRouteBuilder api) =>
        api.MapPost("/ping/echo", EchoHandler.Handle)
            .WithName("Echo")
            .WithSummary("Echoes a message (validation reference slice)")
            .WithValidation<EchoRequest>()
            .AllowAnonymous();
}
