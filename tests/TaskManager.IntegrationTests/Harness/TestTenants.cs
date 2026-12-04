namespace TaskManager.IntegrationTests.Harness;

/// <summary>Roles from PRD-02 FR-02.5.</summary>
public enum TestRole
{
    OrgAdmin,
    ProjectAdmin,
    Member,
    Viewer,
}

/// <summary>A test tenant with one deterministic user per role.</summary>
public sealed record TestTenant(Guid Id, string Name)
{
    public string UserFor(TestRole role) => $"{Name}-{role}".ToLowerInvariant();
}

/// <summary>
/// Tenant A and Tenant B for isolation tests (tests/CLAUDE.md). Stable IDs only for now;
/// S-02-01 seeds the real tenants, memberships and users behind these identities.
/// </summary>
public static class TestTenants
{
    public static readonly TestTenant TenantA = new(Guid.Parse("a0000000-0000-0000-0000-00000000000a"), "TenantA");
    public static readonly TestTenant TenantB = new(Guid.Parse("b0000000-0000-0000-0000-00000000000b"), "TenantB");
}

/// <summary>Shape returned by the test-only <c>/__test/whoami</c> endpoint.</summary>
public sealed record WhoAmI(bool Authenticated, Guid? TenantId, string? UserId, string? Role);
