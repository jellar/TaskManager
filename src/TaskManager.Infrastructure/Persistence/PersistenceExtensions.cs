using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace TaskManager.Infrastructure.Persistence;

public static class PersistenceExtensions
{
    public const string ConnectionName = "taskmanager";

    /// <summary>
    /// Registers <see cref="TaskManagerDbContext"/> on ConnectionStrings:taskmanager (injected by Aspire locally,
    /// by the stamp in Azure — never committed) and the "sql" readiness check.
    /// </summary>
    public static IServiceCollection AddTaskManagerPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<TaskManagerDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString(ConnectionName), sql => sql.EnableRetryOnFailure()));

        services.AddHealthChecks()
            .AddDbContextCheck<TaskManagerDbContext>("sql", tags: ["ready"]);

        return services;
    }

    /// <summary>
    /// Applies pending migrations at startup only in Development and only when Database:MigrateOnStartup is true
    /// (set by the Aspire AppHost). Azure stamps migrate through the migrator (design §6), never at app startup.
    /// </summary>
    public static async Task MigrateDatabaseIfEnabledAsync(this IServiceProvider services, IHostEnvironment environment,
        IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(configuration);
        if (!environment.IsDevelopment() || !configuration.GetValue<bool>("Database:MigrateOnStartup"))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskManagerDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
