using Microsoft.Data.SqlClient;

namespace TaskManager.UnitTests.Infrastructure;

[Trait("Story", "S-01-09")]
public sealed class SqlAuthenticationTests
{
    [Fact]
    public void Should_HaveManagedIdentityProvider_Because_StampsConnectWithoutPasswords()
    {
        // SqlClient 7+ moved Entra authentication into Microsoft.Data.SqlClient.Extensions.Azure. Without it, connection
        // strings with "Authentication=Active Directory Managed Identity" fail at runtime, only in Azure.
        var provider = SqlAuthenticationProvider.GetProvider(SqlAuthenticationMethod.ActiveDirectoryManagedIdentity);

        Assert.NotNull(provider);
    }
}
