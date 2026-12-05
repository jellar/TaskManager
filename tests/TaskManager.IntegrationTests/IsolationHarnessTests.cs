using System.Net.Http.Json;
using TaskManager.IntegrationTests.Harness;

namespace TaskManager.IntegrationTests;

/// <summary>
/// Placeholder isolation test proving the harness and the Isolation filter work (S-01-05 AC5).
/// Real cross-tenant tests arrive with tenant data in PRD-02 (S-02-01, S-02-08).
/// </summary>
[Trait("Story", "S-01-05")]
[Trait("Category", "Isolation")]
[Collection(SqlServerTestGroup.Name)]
public sealed class IsolationHarnessTests(SqlServerFixture sql)
{
    [Fact]
    public async Task Should_GiveTenantsDistinctIdentities()
    {
        await using var factory = new ApiFactory(sql);
        using var a = factory.CreateClientFor(TestTenants.TenantA, TestRole.Member);
        using var b = factory.CreateClientFor(TestTenants.TenantB, TestRole.Member);

        var meA = await a.GetFromJsonAsync<WhoAmI>(new Uri(ApiFactory.WhoAmIPath, UriKind.Relative), TestContext.Current.CancellationToken);
        var meB = await b.GetFromJsonAsync<WhoAmI>(new Uri(ApiFactory.WhoAmIPath, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.NotEqual(meA?.TenantId, meB?.TenantId);
        Assert.NotEqual(meA?.UserId, meB?.UserId);
    }
}
