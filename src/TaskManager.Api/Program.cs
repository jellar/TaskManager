using TaskManager.Api.Configuration;
using TaskManager.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOptions<StampOptions>()
    .BindConfiguration(StampOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

var app = builder.Build();

app.MapGroup("/api/v1").MapEndpointGroups(typeof(Program).Assembly);

await app.RunAsync();
