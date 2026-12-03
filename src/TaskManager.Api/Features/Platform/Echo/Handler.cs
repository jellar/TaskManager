using Microsoft.AspNetCore.Http.HttpResults;

namespace TaskManager.Api.Features.Platform.Echo;

internal static class EchoHandler
{
    public static Ok<EchoResponse> Handle(EchoRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return TypedResults.Ok(new EchoResponse(request.Message));
    }
}
