using Microsoft.Data.SqlClient;

namespace TaskManager.Migrator;

/// <summary>
/// Idempotent T-SQL that creates a contained database user for a managed identity and adds it to roles.
/// Names reach dynamic SQL only through <c>QUOTENAME</c>; values travel as parameters.
/// </summary>
internal static class DatabaseUserSql
{
    /// <summary>
    /// Creates the user from its client ID without an Entra directory lookup (<c>WITH SID … TYPE = E</c>). Fails when a
    /// user with that name exists for a different identity, so a recreated identity never inherits old permissions silently.
    /// </summary>
    public const string EnsureUser = """
        DECLARE @existing varbinary(85) = (SELECT sid FROM sys.database_principals WHERE name = @name);
        IF @existing IS NULL
        BEGIN
            DECLARE @create nvarchar(max) =
                N'CREATE USER ' + QUOTENAME(@name) + N' WITH SID = ' + CONVERT(nvarchar(max), @sid, 1) + N', TYPE = E;';
            EXEC sys.sp_executesql @create;
        END
        ELSE IF SUBSTRING(@existing, 1, 16) <> @sid
            THROW 50001, N'A database user with this name exists for a different identity. Drop it, then redeploy.', 1;
        """;

    public const string EnsureRoleMember = """
        IF NOT EXISTS (
            SELECT 1 FROM sys.database_role_members rm
            JOIN sys.database_principals r ON r.principal_id = rm.role_principal_id
            JOIN sys.database_principals m ON m.principal_id = rm.member_principal_id
            WHERE r.name = @role AND m.name = @name)
        BEGIN
            DECLARE @alter nvarchar(max) = N'ALTER ROLE ' + QUOTENAME(@role) + N' ADD MEMBER ' + QUOTENAME(@name) + N';';
            EXEC sys.sp_executesql @alter;
        END
        """;

    /// <summary>The SID Azure SQL expects for a service principal: its client ID as <c>uniqueidentifier</c> bytes.</summary>
    public static byte[] SidFor(Guid clientId) => clientId.ToByteArray();

    public static SqlParameter[] UserParameters(DatabasePrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        return
        [
            new SqlParameter("@name", System.Data.SqlDbType.NVarChar, 128) { Value = principal.Name },
            new SqlParameter("@sid", System.Data.SqlDbType.VarBinary, 16) { Value = SidFor(principal.ClientId) },
        ];
    }

    public static SqlParameter[] RoleParameters(DatabasePrincipal principal, string role)
    {
        ArgumentNullException.ThrowIfNull(principal);
        return
        [
            new SqlParameter("@name", System.Data.SqlDbType.NVarChar, 128) { Value = principal.Name },
            new SqlParameter("@role", System.Data.SqlDbType.NVarChar, 128) { Value = role },
        ];
    }
}
