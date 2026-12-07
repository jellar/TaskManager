# syntax=docker/dockerfile:1
# Worker image (S-01-09). Build context: repository root (azure.yaml).
FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ src/
RUN dotnet publish src/TaskManager.Worker/TaskManager.Worker.csproj -c Release -o /out/worker -p:UseAppHost=false

# Chiseled (no shell, non-root) "-extra" variant: it includes ICU, which SqlClient requires (S-01-04).
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra
WORKDIR /app
COPY --from=build /out/worker ./
EXPOSE 8080
ENTRYPOINT ["dotnet", "TaskManager.Worker.dll"]
