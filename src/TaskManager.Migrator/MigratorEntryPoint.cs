using Microsoft.Extensions.Options;

namespace TaskManager.Migrator;

/// <summary>Runs the migrator once and maps the outcome to an exit code (0 = revision may start).</summary>
internal static partial class MigratorEntryPoint
{
    public static async Task<int> RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(MigratorEntryPoint));
        try
        {
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DatabaseMigrator>().RunAsync(cancellationToken);
            LogSucceeded(logger);
            return 0;
        }
        catch (OptionsValidationException ex)
        {
            LogInvalidConfiguration(logger, ex.Failures);
            return 2;
        }
#pragma warning disable CA1031 // Any failure must become a non-zero exit code so the revision does not start.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogFailed(logger, ex);
            return 1;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Migrator finished")]
    private static partial void LogSucceeded(ILogger logger);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Migrator configuration is invalid: {Failures}")]
    private static partial void LogInvalidConfiguration(ILogger logger, IEnumerable<string> failures);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Migrator failed; the new revision will not start")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
