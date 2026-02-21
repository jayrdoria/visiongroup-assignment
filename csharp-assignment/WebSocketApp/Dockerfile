# ── Stage 1: Build ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore dependencies first (cached layer — only re-runs when .csproj changes)
COPY WebSocketApp.csproj .
RUN dotnet restore

# Copy remaining source and publish
COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore

# ── Stage 2: Runtime ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

# Program.cs calls app.Run("http://0.0.0.0:5001") so the server always
# binds to port 5001 regardless of environment variables.
EXPOSE 5001

ENTRYPOINT ["dotnet", "WebSocketApp.dll"]
