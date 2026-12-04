using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace TaskManager.IntegrationTests.Harness;

/// <summary>
/// Hosts the API against the collection's SQL Server container, with test authentication and a
/// test-only <c>/__test/whoami</c> endpoint (S-01-05).
/// </summary>
public sealed class ApiFactory(SqlServerFixture sql, string database = SqlServerFixture.Database, bool migrateOnStartup = false)
    : WebApplicationFactory<Program>
{
    public const string WhoAmIPath = "/__test/whoami";

    /// <summary>Client authenticated as <paramref name="role"/> in <paramref name="tenant"/>.</summary>
    public HttpClient CreateClientFor(TestTenant tenant, TestRole role)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TenantHeader, tenant.Id.ToString());
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, tenant.UserFor(role));
        client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, role.ToString());
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder
            .UseEnvironment("Development")
            .UseSetting("ConnectionStrings:taskmanager", sql.ConnectionStringFor(database))
            .UseSetting("Database:MigrateOnStartup", migrateOnStartup ? "true" : "false")
            .ConfigureTestServices(services =>
            {
                services.AddAuthentication(TestAuthHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
                services.AddTransient<IStartupFilter, WhoAmIStartupFilter>();
            });
    }

    private sealed class WhoAmIStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.UseAuthentication();
            next(app);
            app.Map(WhoAmIPath, branch => branch.Run(context =>
            {
                var user = context.User;
                var authenticated = user.Identity?.IsAuthenticated == true;
                var tenant = Guid.TryParse(user.FindFirst("tid")?.Value, out var tid) ? tid : (Guid?)null;
                return context.Response.WriteAsJsonAsync(new WhoAmI(
                    authenticated, tenant, user.FindFirst("sub")?.Value, user.FindFirst("roles")?.Value));
            }));
        };
    }
}
