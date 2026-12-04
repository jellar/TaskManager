using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TaskManager.Infrastructure.Health;

/// <summary>
/// Readiness: can the service reach its SQL database? Reports Unhealthy without exception details
/// (they could contain server names) when the connection string is missing or the server is unreachable.
/// EF Core replaces this with a DbContext check in S-01-05.
/// </summary>
internal sealed class SqlReadinessCheck(IConfiguration configuration) : IHealthCheck
{
    public const string ConnectionName = "taskmanager";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var connectionString = configuration.GetConnectionString(ConnectionName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return HealthCheckResult.Unhealthy("Database connection is not configured.");
        }

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            await command.ExecuteScalarAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException or OperationCanceledException or ArgumentException)
        {
            return HealthCheckResult.Unhealthy("Database is unreachable.");
        }
    }
}

public static class HealthCheckBuilderExtensions
{
    /// <summary>Adds the "sql" readiness check (tag "ready") for ConnectionStrings:taskmanager.</summary>
    public static IHealthChecksBuilder AddSqlReadinessCheck(this IHealthChecksBuilder builder) =>
        builder.AddCheck<SqlReadinessCheck>("sql", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5));
}
