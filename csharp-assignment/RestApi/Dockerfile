# ── Stage 1: Build ────────────────────────────────────────────────────────────
# Use the full .NET SDK image so we can restore packages and compile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy the project file first and restore dependencies separately.
# This layer is cached — Docker only re-runs restore when .csproj changes.
COPY RestApi.csproj .
RUN dotnet restore

# Copy the rest of the source code, then publish a Release build
COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore

# ── Stage 2: Runtime ──────────────────────────────────────────────────────────
# Use the smaller ASP.NET runtime image (no compiler tools)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Copy only the published output from the build stage
COPY --from=build /app/publish .

# .NET 8 Docker images default to port 8080 via ASPNETCORE_HTTP_PORTS=8080
# Expose it so Docker knows which port to publish
EXPOSE 8080

ENTRYPOINT ["dotnet", "RestApi.dll"]
