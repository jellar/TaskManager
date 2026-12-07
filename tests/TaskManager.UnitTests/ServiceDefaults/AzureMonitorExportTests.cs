using Azure.Identity;
using Microsoft.Extensions.Hosting;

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
