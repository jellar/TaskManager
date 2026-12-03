using FluentValidation;
using Scalar.AspNetCore;
using TaskManager.Api.Configuration;
using TaskManager.Api.Endpoints;
using TaskManager.Api.Http;
using TaskManager.Infrastructure.Health;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddHealthChecks().AddSqlReadinessCheck();

var stampOptions = builder.Services
    .AddOptions<StampOptions>()
    .BindConfiguration(StampOptions.SectionName)
    .ValidateDataAnnotations();
if (!BuildTimeOpenApi.IsGeneratingDocument)
{
    stampOptions.ValidateOnStart();
}

builder.Services.AddHttpConventions();
builder.Services.AddValidatorsFromAssemblyContaining<Program>(includeInternalTypes: true);

var app = builder.Build();

app.UseHttpConventions();

app.MapDefaultEndpoints();

app.MapOpenApi();
if (app.Environment.IsDevelopment())
{
    app.MapScalarApiReference();
}

app.MapGroup("/api/v1").MapEndpointGroups(typeof(Program).Assembly);

await app.RunAsync();
