using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using TaskManager.Infrastructure.Telemetry;

namespace TaskManager.UnitTests.Infrastructure;

/// <summary>S-01-10 AC2: tenant.id on spans and TenantId in log scopes, only when there is a tenant.</summary>
[Trait("Story", "S-01-10")]
public sealed partial class TenantTelemetryTests
{
    private static readonly Guid TenantA = Guid.Parse("a0000000-0000-0000-0000-00000000000a");

    [Fact]
    public void Should_TagSpanAndOpenLogScope_When_TenantIsKnown()
    {
        using var services = new ServiceCollection().AddFakeLogging().BuildServiceProvider();
        var loggers = services.GetRequiredService<ILoggerFactory>();
        using var activity = new Activity("request").Start();

        using (TenantTelemetry.Enrich(TenantA, activity, loggers.CreateLogger("middleware")))
        {
            var handler = loggers.CreateLogger("handler");
            LogWorkDone(handler);
        }

        Assert.Equal(TenantA.ToString(), activity.GetTagItem(TenantTelemetry.TagName));
        var record = Assert.Single(services.GetFakeLogCollector().GetSnapshot());
        Assert.Contains(record.Scopes.OfType<IEnumerable<KeyValuePair<string, object?>>>().SelectMany(s => s),
            kv => kv.Key == TenantTelemetry.ScopeKey && Equals(kv.Value, TenantA.ToString()));
    }

    [Fact]
    public void Should_AddNothing_When_ThereIsNoTenant()
    {
        using var services = new ServiceCollection().AddFakeLogging().BuildServiceProvider();
        var loggers = services.GetRequiredService<ILoggerFactory>();
        using var activity = new Activity("request").Start();

        using (var scope = TenantTelemetry.Enrich(NullTenantIdAccessor.Instance.TenantId, activity, loggers.CreateLogger("m")))
        {
            Assert.Null(scope);
            var handler = loggers.CreateLogger("handler");
            LogWorkDone(handler);
        }

        Assert.Null(activity.GetTagItem(TenantTelemetry.TagName));
        Assert.Empty(services.GetFakeLogCollector().GetSnapshot().Single().Scopes);
    }

    [Fact]
    public void Should_RegisterNullAccessor_Unless_ARealOneIsRegistered()
    {
        var real = new FixedTenant(TenantA);

        using var defaults = new ServiceCollection().AddTenantTelemetry().BuildServiceProvider();
        using var overridden = new ServiceCollection().AddSingleton<ITenantIdAccessor>(real).AddTenantTelemetry().BuildServiceProvider();

        Assert.Same(NullTenantIdAccessor.Instance, defaults.GetRequiredService<ITenantIdAccessor>());
        Assert.Same(real, overridden.GetRequiredService<ITenantIdAccessor>());
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "work done")]
    private static partial void LogWorkDone(ILogger logger);

    private sealed class FixedTenant(Guid id) : ITenantIdAccessor
    {
        public Guid? TenantId => id;
    }
}
