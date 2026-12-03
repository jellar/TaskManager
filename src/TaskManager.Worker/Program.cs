using TaskManager.Worker;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHostedService<HeartbeatService>();

var app = builder.Build();

await app.RunAsync();
