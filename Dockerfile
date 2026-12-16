# ==============================================================================
# DUKAANONLINE BACKEND — PRODUCTION MULTI-STAGE DOCKERFILE (.NET 8 WEB API)
# ==============================================================================

# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
WORKDIR /src

# Copy solution and project files first to leverage Docker layer caching
COPY Style_Thread.sln ./
COPY Domain/Domain.csproj Domain/
COPY Application/Application.csproj Application/
COPY InfraStructure/InfraStructure.csproj InfraStructure/
COPY WebApi/WebApi.csproj WebApi/
COPY tests/Style_Thread.Architecture.Tests/Style_Thread.Architecture.Tests.csproj tests/Style_Thread.Architecture.Tests/

# Restore NuGet dependencies
RUN dotnet restore Style_Thread.sln

# Copy the remaining source tree
COPY . .

# Run build and publish Release binaries
WORKDIR /src/WebApi
RUN dotnet publish -c Release -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Stage 2: Runtime Image
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS runtime
WORKDIR /app

# Install curl for container health check probes
RUN apk add --no-cache curl icu-libs tzdata

# Set environment defaults
ENV ASPNETCORE_URLS=http://+:5000;http://+:5157 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    ASPNETCORE_ENVIRONMENT=Production \
    TZ=Asia/Kolkata

# Create non-root user for security compliance
RUN addgroup -S dukaan && adduser -S dukaan -G dukaan
RUN chown -R dukaan:dukaan /app

COPY --from=build --chown=dukaan:dukaan /app/publish .

# Expose HTTP ports
EXPOSE 5000 5157

USER dukaan

# Healthcheck probe
HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD curl -f http://localhost:5000/api/PlatformSeed || exit 1

ENTRYPOINT ["dotnet", "WebApi.dll"]
