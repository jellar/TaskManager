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
return await MigratorEntryPoint.RunAsync(host.Services, CancellationToken.None);
