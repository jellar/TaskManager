using System.Diagnostics;
using System.Text.RegularExpressions;

namespace TaskManager.Api.Http;

/// <summary>
/// Accepts a safe X-Correlation-ID from the caller or generates one, echoes it on the response,
/// and adds it to the log scope and current trace activity (S-01-02). Never used for authorization.
/// </summary>
internal sealed partial class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-ID";
    public const string ItemKey = "CorrelationId";

    public async Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[HeaderName];
        var id = incoming.Count == 1 && IsValid(incoming[0]!) ? incoming[0]! : Guid.NewGuid().ToString();

        context.Items[ItemKey] = id;
        // OnStarting survives the exception handler clearing the response headers.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = id;
            return Task.CompletedTask;
        });
        Activity.Current?.SetTag("correlation.id", id);

        using (logger.BeginScope(new Dictionary<string, object?> { [ItemKey] = id }))
        {
            await next(context);
        }
    }

    public static string? Get(HttpContext context) => context.Items[ItemKey] as string;

    internal static bool IsValid(string candidate) => SafeId().IsMatch(candidate);

    [GeneratedRegex(@"\A[A-Za-z0-9-]{1,64}\z", RegexOptions.CultureInvariant)]
    private static partial Regex SafeId();
}
