using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using TaskManager.Api.Configuration;

namespace TaskManager.Api.Features.Platform.Ping;

internal static class PingHandler
{
    public static Ok<PingResponse> Handle(IOptions<StampOptions> stamp, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return TypedResults.Ok(new PingResponse("ok", AppVersion.Current, stamp.Value.Region));
    }
}
