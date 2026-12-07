using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskManager.Infrastructure.Persistence;

namespace TaskManager.Migrator;

/// <summary>
/// Applies pending EF migrations (EF's migration lock serialises concurrent replicas), then ensures the app identities'
/// database users and roles. Any failure propagates, so the init container exits non-zero and the new revision never
/// starts; the previous revision keeps serving.
/// </summary>
internal sealed partial class DatabaseMigrator(
    TaskManagerDbContext db, IOptions<MigratorOptions> options, ILogger<DatabaseMigrator> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        // Validate configuration before touching the database (throws OptionsValidationException).
        var principals = options.Value.Principals;

        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        LogApplyingMigrations(pending.Count);
        await db.Database.MigrateAsync(cancellationToken);

        foreach (var principal in principals)
        {
            await db.Database.ExecuteSqlRawAsync(
                DatabaseUserSql.EnsureUser, DatabaseUserSql.UserParameters(principal), cancellationToken);
            foreach (var role in principal.Roles)
            {
                await db.Database.ExecuteSqlRawAsync(
                    DatabaseUserSql.EnsureRoleMember, DatabaseUserSql.RoleParameters(principal, role), cancellationToken);
            }

            LogUserEnsured(principal.Name, principal.Roles);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying {Count} pending migration(s)")]
    private partial void LogApplyingMigrations(int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database user {Principal} ensured with roles {Roles}")]
    private partial void LogUserEnsured(string principal, IReadOnlyList<string> roles);
}
