namespace TaskManager.Worker;

/// <summary>
/// Placeholder background service proving the Worker host runs and shuts down cleanly (S-01-01).
/// Replaced by the outbox publisher and consumers in later PRDs.
/// </summary>
internal sealed partial class HeartbeatService(ILogger<HeartbeatService> logger, TimeProvider timeProvider) : BackgroundService
{
    internal static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogStarted();
        try
        {
            using var timer = new PeriodicTimer(Interval, timeProvider);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                LogHeartbeat();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }

        LogStopped();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Worker heartbeat service started")]
    private partial void LogStarted();

    [LoggerMessage(Level = LogLevel.Debug, Message = "Worker heartbeat")]
    private partial void LogHeartbeat();

    [LoggerMessage(Level = LogLevel.Information, Message = "Worker heartbeat service stopped")]
    private partial void LogStopped();
}
