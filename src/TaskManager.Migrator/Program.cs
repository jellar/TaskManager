using System.Runtime.InteropServices;
using Microsoft.Extensions.Options;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Migrator;

// Content root = the migrator's own folder: in the API image it lives in /app/migrator while the working directory is /app.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});
builder.Services.AddTaskManagerPersistence(builder.Configuration);
builder.Services.AddOptions<MigratorOptions>().BindConfiguration(MigratorOptions.SectionName);
builder.Services.AddSingleton<IValidateOptions<MigratorOptions>, MigratorOptionsValidator>();
builder.Services.AddScoped<DatabaseMigrator>();

using var host = builder.Build();

// Stop promptly when the platform stops the replica (SIGTERM) or on Ctrl+C: each EF migration runs in its own transaction,
// so a cancelled run leaves the schema at the last completed migration and exits non-zero.
using var stopping = new CancellationTokenSource();
void Stop(PosixSignalContext context)
{
    context.Cancel = true;
    stopping.Cancel();
}

using var sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);
using var sigint = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
return await MigratorEntryPoint.RunAsync(host.Services, stopping.Token);
