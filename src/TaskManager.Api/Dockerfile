# syntax=docker/dockerfile:1
# API image (S-01-09). Build context: repository root (azure.yaml). The image also carries TaskManager.Migrator in
# /app/migrator: the API container app runs it as an init container, so one image version holds both the schema
# change and the code that needs it (design PRD-01 §6).
FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ src/
RUN dotnet publish src/TaskManager.Api/TaskManager.Api.csproj -c Release -o /out/api \
        -p:UseAppHost=false -p:OpenApiGenerateDocuments=false \
 && dotnet publish src/TaskManager.Migrator/TaskManager.Migrator.csproj -c Release -o /out/migrator -p:UseAppHost=false

# Chiseled (no shell, non-root) "-extra" variant: it includes ICU, which SqlClient requires (S-01-04).
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra
WORKDIR /app
COPY --from=build /out/api ./
COPY --from=build /out/migrator ./migrator/
EXPOSE 8080
ENTRYPOINT ["dotnet", "TaskManager.Api.dll"]
