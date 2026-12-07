using Azure.Identity;
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OpenTelemetry;
using OpenTelemetry.Trace;

namespace TaskManager.UnitTests.ServiceDefaults;

/// <summary>S-01-10 AC1: App Insights export in Azure, with the app's managed identity; OTLP stays for local runs.</summary>
[Trait("Story", "S-01-10")]
public sealed class AzureMonitorExportTests
{
    private const string ConnectionString =
        "InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=https://northeurope-0.in.applicationinsights.azure.com/";

    [Theory]
    [InlineData(ConnectionString, true)]
    [InlineData(null, false)]
    [InlineData(" ", false)]
    public void Should_RegisterAzureMonitorExporter_OnlyWhenConnectionStringIsConfigured(string? connectionString, bool expected)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration[ServiceDefaultsExtensions.AppInsightsConnectionStringKey] = connectionString;

        builder.AddServiceDefaults();

        Assert.Equal(expected, HasService(builder, "AzureMonitor"));
    }

    [Fact]
    public void Should_KeepBothExporters_When_OtlpAndAppInsightsAreConfigured()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] = "http://localhost:4317";
        builder.Configuration[ServiceDefaultsExtensions.AppInsightsConnectionStringKey] = ConnectionString;

        builder.AddServiceDefaults();

        Assert.True(HasService(builder, "AzureMonitor"));
        Assert.True(HasService(builder, "Otlp"));
    }

    [Fact]
    public void Should_ConfigureExporterWithIdentityAndWithoutLiveMetrics_When_RunningInAzure()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration[ServiceDefaultsExtensions.AppInsightsConnectionStringKey] = ConnectionString;
        builder.Configuration["AZURE_CLIENT_ID"] = "11111111-1111-1111-1111-111111111111";

        builder.AddServiceDefaults();
        using var host = builder.Build();

        var options = host.Services.GetRequiredService<IOptionsMonitor<AzureMonitorExporterOptions>>().Get(Options.DefaultName);
        Assert.Equal(ConnectionString, options.ConnectionString);
        Assert.IsType<ManagedIdentityCredential>(options.Credential);
        Assert.False(options.EnableLiveMetrics);
        Assert.Null(options.TracesPerSecond);
        Assert.Equal(1.0F, options.SamplingRatio);
    }

    [Fact]
    public void Should_NameTheServiceFromConfiguration_When_OtelServiceNameIsSet()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration["OTEL_SERVICE_NAME"] = "taskmanager-api";

        builder.AddServiceDefaults();
        using var host = builder.Build();

        var resource = host.Services.GetRequiredService<TracerProvider>().GetResource();
        Assert.Contains(resource.Attributes, a => a.Key == "service.name" && Equals(a.Value, "taskmanager-api"));
    }

    [Fact]
    public void Should_AuthenticateWithTheAppIdentity_When_ClientIdIsSet()
    {
        var credential = ServiceDefaultsExtensions.CreateTelemetryCredential("11111111-1111-1111-1111-111111111111");

        Assert.IsType<ManagedIdentityCredential>(credential);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Should_NotProbeOtherCredentials_When_ClientIdIsMissing(string? clientId) =>
        Assert.Null(ServiceDefaultsExtensions.CreateTelemetryCredential(clientId));

    private static bool HasService(HostApplicationBuilder builder, string fragment) =>
        builder.Services.Any(d =>
            (d.ServiceType.FullName ?? string.Empty).Contains(fragment, StringComparison.Ordinal) ||
            (d.ImplementationType?.FullName ?? string.Empty).Contains(fragment, StringComparison.Ordinal));
}
