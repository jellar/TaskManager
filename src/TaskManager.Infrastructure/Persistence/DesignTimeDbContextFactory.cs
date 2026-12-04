using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TaskManager.Infrastructure.Persistence;

/// <summary>
/// Lets <c>dotnet ef migrations add</c> run without starting the API. Adding a migration does not
/// connect to a database; commands that do (database update) need TASKMANAGER_DESIGN_CONNECTION.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TaskManagerDbContext>
{
    public TaskManagerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("TASKMANAGER_DESIGN_CONNECTION")
            ?? "Server=localhost;Database=taskmanager;Integrated Security=false";
        var options = new DbContextOptionsBuilder<TaskManagerDbContext>().UseSqlServer(connectionString).Options;
        return new TaskManagerDbContext(options);
    }
}
