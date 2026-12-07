namespace TaskManager.Infrastructure.Telemetry;

/// <summary>
/// The tenant of the current operation, for telemetry enrichment only (S-01-10). Never use it for authorization or data
/// access: that is <c>ITenantContext</c> (PRD-02), which also registers the real implementation of this interface.
/// Implementations must take the tenant from validated token claims only, never from a header, route or body: the tag
/// and log scope are trusted by operators when they filter telemetry.
/// </summary>
public interface ITenantIdAccessor
{
    /// <summary>The current tenant, or <see langword="null"/> when the operation has none (anonymous, platform).</summary>
    Guid? TenantId { get; }
}

/// <summary>Placeholder until PRD-02 resolves tenants from the signed-in user: no tenant, no enrichment.</summary>
public sealed class NullTenantIdAccessor : ITenantIdAccessor
{
    public static readonly NullTenantIdAccessor Instance = new();

    private NullTenantIdAccessor()
    {
    }

    public Guid? TenantId => null;
}
