using TaskManager.Api.Endpoints;
using TaskManager.Api.Features.Platform.Echo;
using TaskManager.Api.Features.Platform.Ping;

namespace TaskManager.Api.Features.Platform;

/// <summary>Platform area: operational endpoints that are not tenant features.</summary>
internal sealed class PlatformEndpointGroup : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder api)
    {
        var platform = api.MapGroup(string.Empty).WithTags("Platform");
        PingEndpoint.Map(platform);
        EchoEndpoint.Map(platform);
    }
}
