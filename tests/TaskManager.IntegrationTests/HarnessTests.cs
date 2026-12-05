using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.SqlClient;
using TaskManager.IntegrationTests.Harness;

namespace TaskManager.IntegrationTests;

[Trait("Story", "S-01-05")]
[Collection(SqlServerTestGroup.Name)]
public sealed class HarnessTests(SqlServerFixture sql) : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => sql.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Should_ApplyBaselineMigration_Once_ForTheCollection()
    {
        var applied = await sql.QueryAsync<string>("SELECT MigrationId FROM __EFMigrationsHistory", Ct);

        Assert.Contains(applied, id => id.EndsWith("_S01_05_Baseline", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_ServePing_ThroughApiFactory()
    {
        await using var factory = new ApiFactory(sql);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/ping", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Should_ReportReady_When_DatabaseIsReachable()
    {
        await using var factory = new ApiFactory(sql);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Should_ResetData_BetweenTests()
    {
        await sql.ExecuteAsync("IF OBJECT_ID('dbo.HarnessProbe') IS NULL CREATE TABLE dbo.HarnessProbe (Id int NOT NULL)", Ct);
        try
        {
            await sql.ExecuteAsync("INSERT INTO dbo.HarnessProbe (Id) VALUES (1)", Ct);

            await sql.ResetAsync();

            Assert.Equal([0], await sql.QueryAsync<int>("SELECT COUNT(*) FROM dbo.HarnessProbe", Ct));
        }
        finally
        {
            // Leave the shared schema as migrations created it, so other tests do not depend on order.
            await sql.ExecuteAsync("DROP TABLE IF EXISTS dbo.HarnessProbe", Ct);
        }
    }

    [Fact]
    public async Task Should_MigrateOnStartup_When_EnabledForLocalDevelopment()
    {
        var database = $"startup_{Guid.NewGuid():N}";
        await sql.ExecuteAsync($"CREATE DATABASE [{database}]", Ct);
        await using var factory = new ApiFactory(sql, database, migrateOnStartup: true);

        using var _ = factory.CreateClient();

        var applied = await sql.QueryAsync<string>($"SELECT MigrationId FROM [{database}].dbo.__EFMigrationsHistory", Ct);
        Assert.NotEmpty(applied);
    }

    [Fact]
    public async Task Should_AuthenticateAsTenantAndRole_With_TestClient()
    {
        await using var factory = new ApiFactory(sql);
        using var client = factory.CreateClientFor(TestTenants.TenantA, TestRole.ProjectAdmin);

        var me = await client.GetFromJsonAsync<WhoAmI>(new Uri(ApiFactory.WhoAmIPath, UriKind.Relative), Ct);

        Assert.NotNull(me);
        Assert.True(me.Authenticated);
        Assert.Equal(TestTenants.TenantA.Id, me.TenantId);
        Assert.Equal(nameof(TestRole.ProjectAdmin), me.Role);
        Assert.Equal(TestTenants.TenantA.UserFor(TestRole.ProjectAdmin), me.UserId);
    }

    [Fact]
    public async Task Should_BeAnonymous_When_NoTestIdentityIsSent()
    {
        await using var factory = new ApiFactory(sql);
        using var client = factory.CreateClient();

        var me = await client.GetFromJsonAsync<WhoAmI>(new Uri(ApiFactory.WhoAmIPath, UriKind.Relative), Ct);

        Assert.False(me?.Authenticated);
    }
}
