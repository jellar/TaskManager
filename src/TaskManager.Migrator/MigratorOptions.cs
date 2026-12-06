using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace TaskManager.Migrator;

/// <summary>Database principals the migrator keeps in sync (bound from <c>Migrator:Principals</c>).</summary>
internal sealed class MigratorOptions
{
    public const string SectionName = "Migrator";

    public List<DatabasePrincipal> Principals { get; init; } = [];
}

/// <summary>
/// An Entra principal (managed identity) that gets a contained database user. <see cref="ClientId"/> is the identity's
/// client (application) ID: Azure SQL uses it as the user SID, so no directory lookup is needed.
/// </summary>
internal sealed class DatabasePrincipal
{
    public string Name { get; set; } = string.Empty;

    public Guid ClientId { get; set; }

    public List<string> Roles { get; init; } = [];
}

/// <summary>Rejects anything that is not a plain identity name, a real client ID and an allowed data role.</summary>
internal sealed partial class MigratorOptionsValidator : IValidateOptions<MigratorOptions>
{
    /// <summary>Data roles only. DDL stays with the migrator identity (SQL Entra admin).</summary>
    public static readonly IReadOnlySet<string> AllowedRoles =
        new HashSet<string>(["db_datareader", "db_datawriter"], StringComparer.Ordinal);

    public ValidateOptionsResult Validate(string? name, MigratorOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var failures = new List<string>();

        foreach (var principal in options.Principals)
        {
            if (!PrincipalName().IsMatch(principal.Name))
            {
                failures.Add($"Principal name '{principal.Name}' must be 1-128 letters, digits or hyphens.");
            }

            if (principal.ClientId == Guid.Empty)
            {
                failures.Add($"Principal '{principal.Name}' needs its client ID.");
            }

            if (principal.Roles.Count == 0)
            {
                failures.Add($"Principal '{principal.Name}' needs at least one role.");
            }

            failures.AddRange(principal.Roles
                .Where(role => !AllowedRoles.Contains(role))
                .Select(role => $"Role '{role}' for '{principal.Name}' is not allowed (only {string.Join(", ", AllowedRoles)})."));
        }

        failures.AddRange(options.Principals
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => $"Principal '{g.Key}' is configured more than once."));

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9-]{0,127}\z")]
    private static partial Regex PrincipalName();
}
