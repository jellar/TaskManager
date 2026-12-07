extern alias migrator;

using migrator::TaskManager.Migrator;

namespace TaskManager.UnitTests.Migrator;

[Trait("Story", "S-01-09")]
public sealed class MigratorOptionsTests
{
    private static readonly Guid ClientId = Guid.Parse("6f1a2b3c-4d5e-4f60-8a9b-0c1d2e3f4a5b");

    [Fact]
    public void Should_Accept_AppIdentitiesWithDataRoles()
    {
        var result = Validate(Principal("id-api-tm-stg-neu", ClientId, "db_datareader", "db_datawriter"));

        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Fact]
    public void Should_Accept_NoPrincipals_When_OnlyMigrating()
    {
        Assert.True(Validate().Succeeded);
    }

    [Theory]
    [InlineData("id-api]; DROP USER [dbo")]
    [InlineData("")]
    [InlineData("-leading-hyphen")]
    [InlineData("name with spaces")]
    public void Should_RejectPrincipalName_When_NotAPlainIdentityName(string name)
    {
        var result = Validate(Principal(name, ClientId, "db_datareader"));

        Assert.True(result.Failed);
        Assert.Contains("letters, digits or hyphens", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("db_owner")]
    [InlineData("db_ddladmin")]
    [InlineData("db_datareader]; DROP TABLE x; --")]
    public void Should_RejectRole_When_NotADataRole(string role)
    {
        var result = Validate(Principal("id-api", ClientId, role));

        Assert.True(result.Failed);
        Assert.Contains("is not allowed", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_Reject_When_ClientIdMissingOrNoRoles()
    {
        var result = Validate(Principal("id-api", Guid.Empty));

        Assert.True(result.Failed);
        Assert.Contains("client ID", result.FailureMessage, StringComparison.Ordinal);
        Assert.Contains("at least one role", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_Reject_DuplicatePrincipalNames()
    {
        var result = Validate(Principal("id-api", ClientId, "db_datareader"), Principal("ID-API", Guid.NewGuid(), "db_datareader"));

        Assert.True(result.Failed);
        Assert.Contains("more than once", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_UseClientIdAsUniqueidentifierBytes_ForTheSid()
    {
        // Same bytes as T-SQL CAST(CAST('<client id>' AS uniqueidentifier) AS varbinary(16)).
        Assert.Equal(Convert.FromHexString("3C2B1A6F5E4D604F8A9B0C1D2E3F4A5B"), DatabaseUserSql.SidFor(ClientId));
    }

    private static Microsoft.Extensions.Options.ValidateOptionsResult Validate(params DatabasePrincipal[] principals) =>
        new MigratorOptionsValidator().Validate(null, new MigratorOptions { Principals = [.. principals] });

    private static DatabasePrincipal Principal(string name, Guid clientId, params string[] roles) =>
        new() { Name = name, ClientId = clientId, Roles = [.. roles] };
}
