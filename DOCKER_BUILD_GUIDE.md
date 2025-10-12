# 🐳 Docker Build Guide - Livebbank API

Complete guide for building and running the Docker image with Swagger support.

## ✅ What's Included in the Docker Image

### Application Features
- ✅ Livebbank API (all endpoints)
- ✅ **Swagger UI** - Interactive documentation at `/swagger`
- ✅ **Health Checks** - `/health`, `/health/ready`, `/health/live`
- ✅ JWT Authentication
- ✅ Multi-tenant support
- ✅ PostgreSQL integration
- ✅ All 5 classlib projects compiled

### Docker Features
- ✅ Multi-stage build (optimized size)
- ✅ Layer caching (faster rebuilds)
- ✅ Non-root user (security)
- ✅ Health check endpoint
- ✅ Proper labels and metadata
- ✅ Production-ready configuration

## 🚀 Quick Build

### Build the Image
```bash
# From project root
docker build -t livebbank-api:latest -f Livebbank.API/Dockerfile .

# With specific tag
docker build -t livebbank-api:v1.0.0 -f Livebbank.API/Dockerfile .

# For specific platform (M1 Macs, etc)
docker build --platform linux/amd64 -t livebbank-api:latest -f Livebbank.API/Dockerfile .
```

### Run Locally
```bash
# Run the container
docker run -d \
  -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;Database=livebbank_db;Username=livebbank;Password=Thiago1789Ae@;Port=5432" \
  -e JwtSettings__SecretKey="Your-Super-Secret-Key-At-Least-32-Characters-Long" \
  -e JwtSettings__Issuer="Livebbank.API" \
  -e JwtSettings__Audience="Livebbank.Clients" \
  --name livebbank-api \
  livebbank-api:latest

# View logs
docker logs -f livebbank-api

# Test health check
curl http://localhost:8080/health

# Access Swagger UI
# Open browser: http://localhost:8080/swagger

# Stop container
docker stop livebbank-api
docker rm livebbank-api
```

## 🎯 What the Dockerfile Does

### Stage 1: Build (SDK Image)
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build

# 1. Copy all .csproj files
# 2. Run dotnet restore (cached if no project changes)
# 3. Copy all source code
# 4. Build and publish to /app/publish
```

**Projects Included:**
- FiancaAluguel.Common
- FiancaAluguel.DataAccess
- FiancaAluguel.Models
- FiancaAluguel.Repository
- FiancaAluguel.Service
- Livebbank.API (main)

**Packages Included:**
- Swashbuckle.AspNetCore (Swagger)
- AspNetCore.HealthChecks.NpgSql
- JWT Bearer Authentication
- Entity Framework Core
- PostgreSQL Driver
- QuestPDF
- All dependencies

### Stage 2: Runtime (ASP.NET Image)
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final

# 1. Install curl (for health checks)
# 2. Create non-root user (security)
# 3. Copy published app from build stage
# 4. Set proper permissions
# 5. Configure health check
# 6. Add metadata labels
# 7. Run as non-root user
```

**Result:**
- Small image size (~220MB)
- Secure (non-root user)
- Health checks enabled
- Production optimized

## 📦 Build Script Usage

### Using PowerShell Script
```powershell
# Build and push to registry (with tests)
.\scripts\build-and-push.ps1 `
  -Registry "your-registry.azurecr.io" `
  -Version "v1.0.0"

# Skip tests
.\scripts\build-and-push.ps1 `
  -Registry "your-registry.azurecr.io" `
  -Version "v1.0.0" `
  -SkipTests

# Build only (no push)
.\scripts\build-and-push.ps1 `
  -Registry "local" `
  -Version "dev" `
  -SkipTests
```

## 🔍 Verify the Build

### Check Image Size
```bash
docker images livebbank-api
# Should be around 220-250 MB
```

### Inspect Image Contents
```bash
# List files in the image
docker run --rm livebbank-api:latest ls -la /app

# Should show:
# - Livebbank.api.dll
# - FiancaAluguel.Common.dll
# - FiancaAluguel.DataAccess.dll
# - FiancaAluguel.Models.dll
# - FiancaAluguel.Repository.dll
# - FiancaAluguel.Service.dll
# - Swashbuckle.AspNetCore.Swagger.dll
# - Swashbuckle.AspNetCore.SwaggerUI.dll
# - All other dependencies
```

### Check Image Metadata
```bash
docker inspect livebbank-api:latest

# Look for:
# - Labels (maintainer, version, description)
# - Healthcheck configuration
# - User (should be appuser, not root)
# - Exposed ports (8080)
```

### Test Health Check
```bash
# Run container
docker run -d -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;..." \
  --name test-api \
  livebbank-api:latest

# Wait a few seconds for startup
sleep 10

# Check health
docker inspect --format='{{.State.Health.Status}}' test-api
# Should show: healthy

# Manually test
curl http://localhost:8080/health
# Should return: Healthy

# Cleanup
docker stop test-api && docker rm test-api
```

## 🧪 Test Swagger in Docker

```bash
# 1. Run container with environment variables
docker run -d -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;Database=livebbank_db;Username=livebbank;Password=Thiago1789Ae@;Port=5432" \
  -e JwtSettings__SecretKey="Livebbank_Super_Secret_Key_2024_For_JWT_Authentication_At_Least_32_Characters_Long" \
  -e JwtSettings__Issuer="Livebbank.API" \
  -e JwtSettings__Audience="Livebbank.Clients" \
  -e JwtSettings__ExpirationMinutes="60" \
  --name livebbank-swagger-test \
  livebbank-api:latest

# 2. Wait for startup
docker logs -f livebbank-swagger-test

# 3. Open Swagger in browser
# Windows:
start http://localhost:8080/swagger

# Mac/Linux:
open http://localhost:8080/swagger

# 4. Test endpoints
# - Try POST /api/client/onboard
# - Get credentials
# - Authenticate with API Key
# - Test protected endpoints

# 5. Cleanup
docker stop livebbank-swagger-test
docker rm livebbank-swagger-test
```

## 🔐 Security Features

### Non-Root User
```dockerfile
# Container runs as user 'appuser' (UID 1001)
# Not as root (UID 0)
USER appuser
```

**Benefits:**
- Reduced attack surface
- Kubernetes security policies compliant
- Best practice for production

### Read-Only Filesystem (Optional)
```bash
# Run with read-only root filesystem
docker run -d \
  --read-only \
  --tmpfs /tmp \
  -p 8080:8080 \
  livebbank-api:latest
```

## 🚢 Push to Registry

### Azure Container Registry
```bash
# Login
az acr login --name yourregistry

# Tag
docker tag livebbank-api:latest yourregistry.azurecr.io/livebbank-api:v1.0.0

# Push
docker push yourregistry.azurecr.io/livebbank-api:v1.0.0
```

### Docker Hub
```bash
# Login
docker login

# Tag
docker tag livebbank-api:latest yourusername/livebbank-api:v1.0.0

# Push
docker push yourusername/livebbank-api:v1.0.0
```

### Private Registry
```bash
# Login
docker login your-registry.com

# Tag
docker tag livebbank-api:latest your-registry.com/livebbank-api:v1.0.0

# Push
docker push your-registry.com/livebbank-api:v1.0.0
```

## 🎯 Environment Variables

### Required Variables
```bash
ConnectionStrings__DefaultConnection  # PostgreSQL connection
JwtSettings__SecretKey               # JWT secret (min 32 chars)
JwtSettings__Issuer                  # JWT issuer
JwtSettings__Audience                # JWT audience
```

### Optional Variables
```bash
ASPNETCORE_ENVIRONMENT               # Default: Production
ASPNETCORE_URLS                      # Default: http://+:8080
JwtSettings__ExpirationMinutes       # Default: 60
Assertiva__ApiBaseUrl                # Assertiva API
Assertiva__ClientId                  # Assertiva credentials
Assertiva__ClientSecret              # Assertiva credentials
Clicksign__BaseUrl                   # Clicksign API
Clicksign__ApiKey                    # Clicksign credentials
```

## 📊 Image Size Optimization

Current build produces ~220-250 MB image.

### Already Optimized
✅ Multi-stage build (only runtime files)
✅ No SDK in final image
✅ Minimal base image (aspnet:9.0)
✅ Layer caching for dependencies

### Further Optimization (Optional)
```dockerfile
# Use Alpine image (smaller but may have compatibility issues)
FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS final

# Trim unnecessary files
RUN dotnet publish --self-contained false /p:PublishTrimmed=true
```

## 🐛 Troubleshooting

### Build Fails with "Project Not Found"
**Problem:** Running from wrong directory

**Solution:**
```bash
# Must run from project root
cd c:\Users\Emmerson Souza\Desktop\Repos\Livebbank
docker build -f Livebbank.API/Dockerfile .
```

### Large Image Size
**Problem:** Not using multi-stage build

**Solution:** Use the provided Dockerfile (already optimized)

### Health Check Fails
**Problem:** Database not accessible

**Solution:**
```bash
# Use correct connection string
# Use host.docker.internal for local database
-e ConnectionStrings__DefaultConnection="Host=host.docker.internal;..."
```

### Swagger Not Loading
**Problem:** Environment variable override

**Solution:**
```bash
# Don't set ASPNETCORE_ENVIRONMENT=Development in production
# Swagger is enabled in all environments now
```

### Permission Denied
**Problem:** Running as root, volume permissions

**Solution:**
```bash
# Container runs as UID 1001
# Ensure volumes are writable by UID 1001
chown -R 1001:1001 /path/to/volume
```

## 📈 Performance Tips

### Build Performance
```bash
# Use BuildKit for parallel builds
DOCKER_BUILDKIT=1 docker build -f Livebbank.API/Dockerfile .

# Use build cache from registry
docker build --cache-from your-registry.com/livebbank-api:latest \
  -f Livebbank.API/Dockerfile .
```

### Runtime Performance
```bash
# Set resource limits
docker run -d \
  --memory="512m" \
  --cpus="1.0" \
  -p 8080:8080 \
  livebbank-api:latest
```

## 🔗 Related Documentation

- **[KUBERNETES_DEPLOYMENT.md](./KUBERNETES_DEPLOYMENT.md)** - Deploy to K8s
- **[DOCKER_KUBERNETES.md](./DOCKER_KUBERNETES.md)** - Quick commands
- **[SWAGGER_GUIDE.md](./SWAGGER_GUIDE.md)** - Using Swagger UI
- **[Dockerfile](./Livebbank.API/Dockerfile)** - The actual Dockerfile

## ✅ Pre-Deployment Checklist

Before deploying to production:

- [ ] Update version label in Dockerfile
- [ ] Update registry in build scripts
- [ ] Set secure JWT secret
- [ ] Configure production connection string
- [ ] Test health checks
- [ ] Verify Swagger loads
- [ ] Test all endpoints
- [ ] Scan image for vulnerabilities
- [ ] Push to registry
- [ ] Update Kubernetes manifests with new image tag

## 🎯 Next Steps

1. ✅ Build Docker image
2. ✅ Test locally
3. ✅ Verify Swagger works
4. ⏭️ Push to registry
5. ⏭️ Deploy to Kubernetes
6. ⏭️ Test in production

---

**Status:** ✅ Docker Build Ready with Swagger  
**Image Size:** ~220-250 MB  
**Swagger:** Enabled at `/swagger`  
**Health Checks:** Enabled at `/health`  
**Security:** Non-root user (UID 1001)
