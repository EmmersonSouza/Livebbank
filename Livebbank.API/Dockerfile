# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files for restore (layer caching)
COPY FiancaAluguel.Common/FiancaAluguel.Common.csproj FiancaAluguel.Common/
COPY FiancaAluguel.DataAccess/FiancaAluguel.DataAccess.csproj FiancaAluguel.DataAccess/
COPY FiancaAluguel.Models/FiancaAluguel.Models.csproj FiancaAluguel.Models/
COPY FiancaAluguel.Repository/FiancaAluguel.Repository.csproj FiancaAluguel.Repository/
COPY FiancaAluguel.Service/FiancaAluguel.Service.csproj FiancaAluguel.Service/
COPY Livebbank.API/Livebbank.api.csproj Livebbank.API/

# Restore dependencies
RUN dotnet restore Livebbank.API/Livebbank.api.csproj

# Copy all source code
COPY FiancaAluguel.Common/ FiancaAluguel.Common/
COPY FiancaAluguel.DataAccess/ FiancaAluguel.DataAccess/
COPY FiancaAluguel.Models/ FiancaAluguel.Models/
COPY FiancaAluguel.Repository/ FiancaAluguel.Repository/
COPY FiancaAluguel.Service/ FiancaAluguel.Service/
COPY Livebbank.API/ Livebbank.API/

# Build and publish
WORKDIR /src/Livebbank.API
RUN dotnet publish Livebbank.api.csproj -c Release -o /app/publish /p:UseAppHost=false --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Create non-root user for security
RUN addgroup --system --gid 1001 appgroup && \
    adduser --system --uid 1001 --ingroup appgroup appuser

# Expose the container port
EXPOSE 8080

# Environment variables
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

# Copy published files
COPY --from=build /app/publish .

# Change ownership to non-root user
RUN chown -R appuser:appgroup /app

# Switch to non-root user
USER appuser

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

# Labels for metadata
LABEL maintainer="Livebbank Team" \
      version="1.0.0" \
      description="Livebbank API - Multi-tenant SaaS for Real Estate" \
      org.opencontainers.image.source="https://github.com/your-repo/livebbank" \
      org.opencontainers.image.documentation="https://api.livebbank.com/swagger"

ENTRYPOINT ["dotnet", "Livebbank.api.dll"]


