using Microsoft.EntityFrameworkCore;

namespace TaskManager.Infrastructure.Persistence;

/// <summary>
/// The single EF Core context for TaskManager (S-01-05). Entities arrive with PRD-02/03; configurations
/// live in <c>Persistence/Configurations/*Configuration.cs</c> and are applied from this assembly.
/// </summary>
public sealed class TaskManagerDbContext(DbContextOptions<TaskManagerDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaskManagerDbContext).Assembly);
    }
}
