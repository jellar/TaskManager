extern alias worker;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using worker::TaskManager.Worker;

namespace TaskManager.UnitTests.Worker;

// Since .NET 10, BackgroundService.StartAsync runs ExecuteAsync on a background thread,
// so tests wait for the "started" log before acting on the service.
[Trait("Story", "S-01-01")]
public sealed class HeartbeatServiceTests
{
    private readonly FakeLogger<HeartbeatService> _logger = new();
    private readonly FakeTimeProvider _time = new();

    [Fact]
    public async Task Should_LogStartup_When_Started()
    {
        using var service = new HeartbeatService(_logger, _time);

        await service.StartAsync(TestContext.Current.CancellationToken);
        var started = await WaitForAsync(() => HasLog(LogLevel.Information, "started"));
        await service.StopAsync(TestContext.Current.CancellationToken);

        Assert.True(started, "Expected an Information log containing 'started'.");
    }

    [Fact]
    public async Task Should_StopCleanly_When_StoppingTokenIsCancelled()
    {
        using var service = new HeartbeatService(_logger, _time);
        await service.StartAsync(TestContext.Current.CancellationToken);
        await WaitForAsync(() => HasLog(LogLevel.Information, "started"));

        await service.StopAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(service.ExecuteTask);
        Assert.True(service.ExecuteTask.IsCompletedSuccessfully);
        Assert.True(HasLog(LogLevel.Information, "stopped"));
    }

    [Fact]
    public async Task Should_LogHeartbeat_When_IntervalElapses()
    {
        using var service = new HeartbeatService(_logger, _time);
        await service.StartAsync(TestContext.Current.CancellationToken);
        await WaitForAsync(() => HasLog(LogLevel.Information, "started"));

        // Advance repeatedly: the timer may be created just after the "started" log.
        var beat = await WaitForAsync(() =>
        {
            _time.Advance(HeartbeatService.Interval);
            return HasLog(LogLevel.Debug, "heartbeat");
        });
        await service.StopAsync(TestContext.Current.CancellationToken);

        Assert.True(beat, "Expected a Debug heartbeat log after the interval elapsed.");
    }

    private bool HasLog(LogLevel level, string text) =>
        _logger.Collector.GetSnapshot().Any(r => r.Level == level && r.Message.Contains(text, StringComparison.OrdinalIgnoreCase));

    private static async Task<bool> WaitForAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200; i++)
        {
            if (condition())
            {
                return true;
            }

            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        return false;
    }
}
