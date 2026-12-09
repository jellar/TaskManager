using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Telemetry;
using TaskManager.Worker;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddTaskManagerPersistence(builder.Configuration);
builder.Services.AddTenantTelemetry();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHostedService<HeartbeatService>();

var app = builder.Build();

// Health endpoints only: Container Apps probes need HTTP even though the Worker has no API.
app.MapDefaultEndpoints();

await app.RunAsync();
