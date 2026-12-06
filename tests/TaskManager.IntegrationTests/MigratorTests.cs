extern alias migrator;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using migrator::TaskManager.Migrator;
using TaskManager.Infrastructure.Persistence;
using TaskManager.IntegrationTests.Harness;

namespace TaskManager.IntegrationTests;

/// <summary>
/// The migrator against real SQL Server. <c>CREATE USER … WITH SID, TYPE = E</c> exists only in Azure SQL, so these tests
/// pre-create users <c>WITHOUT LOGIN</c> and cover everything around it: migrations, SID matching, refusal and roles.
/// </summary>
[Trait("Story", "S-01-09")]
[Collection(SqlServerTestGroup.Name)]
public sealed class MigratorTests(SqlServerFixture sql) : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly string _database = $"migrator_{Guid.NewGuid():N}";

    public async ValueTask InitializeAsync() => await sql.ExecuteAsync($"CREATE DATABASE [{_database}]", Ct);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Should_ApplyAllMigrations_When_DatabaseIsEmpty()
    {
        await RunMigratorAsync();

        await using var db = NewContext();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync(Ct));
        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync(Ct));
    }

    [Fact]
    public async Task Should_EncodeClientIdLikeSqlServer_ForTheSid()
    {
        var clientId = Guid.NewGuid();

        var sqlBytes = await ScalarAsync<byte[]>($"SELECT CAST(CAST('{clientId}' AS uniqueidentifier) AS varbinary(16))");

        Assert.Equal(sqlBytes, DatabaseUserSql.SidFor(clientId));
    }

    [Fact]
    public async Task Should_ReuseUserAndGrantRolesOnce_When_SidMatches()
    {
        var principal = await PreCreateUserAsync("id-api-probe", "db_datareader", "db_datawriter");

        await RunMigratorAsync(principal);
        await RunMigratorAsync(principal); // a second revision must be a no-op

        var roles = await RolesOfAsync(principal.Name);
        Assert.Equal(["db_datareader", "db_datawriter"], roles);
    }

    [Fact]
    public async Task Should_Fail_When_UserNameBelongsToAnotherIdentity()
    {
        var principal = await PreCreateUserAsync("id-worker-probe", "db_datareader");
        principal.ClientId = Guid.NewGuid(); // identity was recreated: same name, new client ID

        var ex = await Assert.ThrowsAsync<SqlException>(() => RunMigratorAsync(principal));

        Assert.Equal(50001, ex.Number);
        Assert.Empty(await RolesOfAsync(principal.Name));
    }

    [Fact]
    public async Task Should_NotTouchTheDatabase_When_ConfigurationIsInvalid()
    {
        var invalid = new DatabasePrincipal { Name = "bad name", ClientId = Guid.Empty };
        await using var db = NewContext();
        var options = new OptionsManager<MigratorOptions>(new OptionsFactory<MigratorOptions>(
            [new ConfigureNamedOptions<MigratorOptions>(Options.DefaultName, o => o.Principals.Add(invalid))],
            [], [new MigratorOptionsValidator()]));

        await Assert.ThrowsAsync<OptionsValidationException>(
            () => new DatabaseMigrator(db, options, NullLogger<DatabaseMigrator>.Instance).RunAsync(Ct));

        Assert.NotEmpty(await db.Database.GetPendingMigrationsAsync(Ct));
    }

    private async Task RunMigratorAsync(params DatabasePrincipal[] principals)
    {
        await using var db = NewContext();
        var options = Options.Create(new MigratorOptions { Principals = [.. principals] });
        await new DatabaseMigrator(db, options, NullLogger<DatabaseMigrator>.Instance).RunAsync(Ct);
    }

    /// <summary>Creates a user the way Azure SQL would have, and returns a principal whose client ID maps to its SID.</summary>
    private async Task<DatabasePrincipal> PreCreateUserAsync(string name, params string[] roles)
    {
        await ExecuteAsync($"CREATE USER [{name}] WITHOUT LOGIN");
        var sid = await ScalarAsync<byte[]>($"SELECT sid FROM sys.database_principals WHERE name = N'{name}'");
        return new DatabasePrincipal { Name = name, ClientId = new Guid(sid.AsSpan(0, 16)), Roles = [.. roles] };
    }

    private async Task<List<string>> RolesOfAsync(string member)
    {
        await using var db = NewContext();
        return await db.Database.SqlQueryRaw<string>(
            """
            SELECT r.name AS Value FROM sys.database_role_members rm
            JOIN sys.database_principals r ON r.principal_id = rm.role_principal_id
            JOIN sys.database_principals m ON m.principal_id = rm.member_principal_id
            WHERE m.name = {0}
            """, member).OrderBy(n => n).ToListAsync(Ct);
    }

    private async Task ExecuteAsync(string commandText)
    {
        await using var connection = new SqlConnection(sql.ConnectionStringFor(_database));
        await connection.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        await command.ExecuteNonQueryAsync(Ct);
    }

    private async Task<T> ScalarAsync<T>(string commandText)
    {
        await using var connection = new SqlConnection(sql.ConnectionStringFor(_database));
        await connection.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        return (T)(await command.ExecuteScalarAsync(Ct))!;
    }

    private TaskManagerDbContext NewContext() =>
        new(new DbContextOptionsBuilder<TaskManagerDbContext>().UseSqlServer(sql.ConnectionStringFor(_database)).Options);
}
