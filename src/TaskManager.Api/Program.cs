using TaskManager.Api.Configuration;
using TaskManager.Api.Features.Platform.Ping;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOptions<StampOptions>()
    .BindConfiguration(StampOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

var app = builder.Build();

var api = app.MapGroup("/api/v1");
api.MapPing();

await app.RunAsync();
