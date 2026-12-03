using System.Reflection;

namespace TaskManager.Api.Configuration;

internal static class BuildTimeOpenApi
{
    /// <summary>
    /// True while Microsoft.Extensions.ApiDescription.Server generates openapi/v1.json at build time.
    /// The app is started without stamp configuration then, so fail-fast validation is skipped.
    /// </summary>
    public static bool IsGeneratingDocument { get; } =
        Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
}
