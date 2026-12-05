// Local stack for TaskManager (S-01-04): dotnet run --project src/TaskManager.AppHost
// Containers need Docker (or Podman). Connection info flows only through resource references.
var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddSqlServer("sql")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);
var database = sql.AddDatabase("taskmanager");

var storage = builder.AddAzureStorage("storage").RunAsEmulator();
var blobs = storage.AddBlobs("blobs");

var messaging = builder.AddAzureServiceBus("messaging").RunAsEmulator();
messaging.AddServiceBusTopic("domain-events");

var api = builder.AddDotnetProject("api", "../TaskManager.Api/TaskManager.Api.csproj")
    .WithReference(database).WaitFor(database)
    .WithReference(blobs)
    .WithReference(messaging)
    .WithEnvironment("Database__MigrateOnStartup", "true")
    .WithHttpHealthCheck("/health/ready");

builder.AddDotnetProject("worker", "../TaskManager.Worker/TaskManager.Worker.csproj")
    .WithReference(database).WaitFor(database)
    .WithReference(messaging)
    .WithHttpHealthCheck("/health/ready");

builder.AddJavaScriptApp("web", "../../web", "start")
    .WithHttpEndpoint(port: 4200, env: "PORT")
    .WithExternalHttpEndpoints()
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
