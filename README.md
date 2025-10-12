# Livebbank - Real Estate Agency SaaS Platform

A .NET 9 multi-tenant SaaS API for managing real estate agencies with WordPress integration. Features JWT authentication, client credential management, and comprehensive agency operations using PostgreSQL with Entity Framework Core.

## 🏗️ Architecture

### Project Structure
```
Livebbank/
├── Livebbank.API/              # Web API Layer
├── FiancaAluguel.Service/      # Business Logic Layer
├── FiancaAluguel.Repository/   # Data Access Layer (Repository Pattern)
├── FiancaAluguel.DataAccess/   # EF Core DbContext
├── FiancaAluguel.Models/       # Domain Models
├── FiancaAluguel.Common/       # Shared utilities
└── FiancaAluguel.Test/         # Unit Tests
```

### Design Patterns
- **Repository Pattern**: Generic repository with specific implementations
- **Unit of Work**: Transaction management and coordinated saves
- **Dependency Injection**: All services registered in DI container
- **Soft Delete**: Entities marked as deleted instead of physical deletion
- **Multi-Tenancy**: Agency-scoped data isolation with JWT claims
- **Authentication**: JWT Bearer tokens with Client ID/Secret and API Key support

## 📦 Technologies

- **.NET 9.0**
- **PostgreSQL** (via Npgsql.EntityFrameworkCore.PostgreSQL)
- **Entity Framework Core 9.0.9**
- **ASP.NET Core Web API**
- **JWT Authentication** (Microsoft.AspNetCore.Authentication.JwtBearer)
- **Swagger/OpenAPI** for API documentation
- **xUnit** for unit and integration tests
- **Docker** for containerization

## 🗃️ Database Models

### BaseModel
All entities inherit from `BaseModel`:
- `Id` (long) - Primary key
- `UniqueId` (Guid) - Unique identifier
- `CreatedAt` (DateTime)
- `UpdatedAt` (DateTime?)
- `DeletedAt` (DateTime?)
- `IsDeleted` (bool)

### RealStateAgency
- One-to-One with `RealStateAgencyInformation`
- One-to-One with `RealStateAgencyAddress`
- One-to-Many with `Employee`

### Employee
- One-to-One with `EmployeeContact`
- Many-to-One with `RealStateAgency`

## 🚀 API Endpoints

### 🔓 Public Endpoints (No Authentication Required)

#### Client Onboarding (`/api/client`)
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/client/onboard` | **⭐ Complete agency onboarding** - Creates agency + API credentials in one call |
| POST | `/api/client/auth/apikey` | Authenticate with API Key (returns JWT token) |
| POST | `/api/auth/token` | Authenticate with Client ID + Secret (returns JWT token) |

### 🔒 Protected Endpoints (Require JWT Authentication)

#### Client Management (`/api/client`)
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/client/register` | Register new client for existing agency |
| POST | `/api/client/regenerate-apikey` | Regenerate API Key only |
| POST | `/api/client/regenerate-credentials/{id}` | Regenerate all credentials |
| GET | `/api/client/list` | **⚠️ Protected** - List all clients (WordPress cache) |
| GET | `/api/client/external/{externalId}` | Get client by WordPress/external ID |
| GET | `/api/client/agency/{agencyId}` | Get client by agency ID |
| POST | `/api/client/deactivate/{id}` | Deactivate a client |

#### RealStateAgency Management (`/api/realstateagency`)
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/realstateagency` | Get all agencies |
| GET | `/api/realstateagency/{id}` | Get agency by ID |
| GET | `/api/realstateagency/uuid/{uuid}` | Get agency by UUID |
| GET | `/api/realstateagency/cnpj/{cnpj}` | Get agency by CNPJ |
| POST | `/api/realstateagency` | Create new agency |
| PUT | `/api/realstateagency/{id}` | Update agency |
| DELETE | `/api/realstateagency/{id}` | Delete agency (soft delete) |

#### Scoring (`/api/scoring`) - Multi-Tenant Isolated
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/scoring/analise` | Request credit score analysis |
| GET | `/api/scoring/analise/{id}` | Get analysis result |
| POST | `/api/scoring/analise/{id}/adicionar-requisitantes` | Add more applicants |
| GET | `/api/scoring/planos` | Get available guarantee plans |
| POST | `/api/scoring/selecionar-plano` | Select a plan |
| POST | `/api/scoring/analise/{id}/dados-complementares` | Save property details |

## ⚙️ Configuration

### Connection String
Update `appsettings.json` or `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=livebbank_db;Username=postgres;Password=your_password;Port=5432"
  },
  "JwtSettings": {
    "SecretKey": "your-secret-key-min-32-chars-long",
    "Issuer": "Livebbank.API",
    "Audience": "Livebbank.Client",
    "ExpirationMinutes": "60"
  }
}
```

### Dependency Injection (Program.cs)
```csharp
// PostgreSQL
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repository Pattern & Unit of Work
builder.Services.AddScoped<IRealStateAgencyRepository, RealStateAgencyRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Services
builder.Services.AddScoped<IRealStateAgencyService, RealStateAgencyService>();
```

## 🔧 Setup & Run

### Option 1: Run with Docker (Recommended)

1. **Start PostgreSQL with Docker Compose:**
```bash
docker-compose up -d
```

2. **Run Migrations:**
```bash
dotnet ef database update --project FiancaAluguel.DataAccess --startup-project Livebbank.API
```

3. **Run the API:**
```bash
cd Livebbank.API
dotnet run
```

### Option 2: Manual Setup

1. **Install .NET 9 SDK**
Ensure you have .NET 9 SDK installed.

2. **Install PostgreSQL**
Install PostgreSQL 15+ locally.

3. **Update Connection String**
Edit `appsettings.Development.json` with your PostgreSQL credentials.

4. **Create Database Migration**
```bash
dotnet ef migrations add InitialCreate --project FiancaAluguel.DataAccess --startup-project Livebbank.API
```

5. **Update Database**
```bash
dotnet ef database update --project FiancaAluguel.DataAccess --startup-project Livebbank.API
```

6. **Run the API**
```bash
cd Livebbank.API
dotnet run
```

The API will be available at:
- HTTPS: `https://localhost:5001`
- HTTP: `http://localhost:5000`
- Swagger: `https://localhost:5001/swagger`

## 📝 Quick Start Examples

### 1. Onboard a New Agency (No Auth Required)
```bash
curl -X POST https://localhost:5001/api/client/onboard \
  -H "Content-Type: application/json" \
  -d '{
    "agencyName": "Imobiliária Silva & Santos",
    "cnpj": "12345678901234",
    "email": "contato@silva.com",
    "phone": "11987654321",
    "cep": "01234567",
    "logradouro": "Rua das Flores",
    "numero": "123",
    "bairro": "Centro",
    "cidade": "São Paulo",
    "uf": "SP",
    "externalId": "wp_456"
  }'
```

**Response:**
```json
{
  "success": true,
  "data": {
    "agencyId": 1,
    "externalId": "wp_456",
    "clientId": "client_abc123...",
    "clientSecret": "secret_xyz...",
    "apiKey": "lbb_...",
    "agencyName": "Imobiliária Silva & Santos"
  }
}
```

### 2. Authenticate with API Key
```bash
curl -X POST https://localhost:5001/api/client/auth/apikey \
  -H "Content-Type: application/json" \
  -d '{
    "apiKey": "lbb_..."
  }'
```

**Response:**
```json
{
  "success": true,
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "tokenType": "Bearer",
    "expiresIn": 3600
  }
}
```

### 3. Use JWT Token in Protected Endpoints
```bash
curl -X GET https://localhost:5001/api/scoring/planos \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

## 🧪 Testing

### Interactive API Testing with Swagger
Access Swagger UI when the API is running:
```
https://localhost:5001/swagger
```

**Features:**
- ✅ Interactive API documentation
- ✅ Try all endpoints directly in browser
- ✅ Built-in JWT authentication
- ✅ Request/Response examples
- ✅ Schema validation

📖 **[Complete Swagger Guide](./SWAGGER_GUIDE.md)**

### Run Automated Tests
```bash
# Run all tests
dotnet test

# Unit tests only
dotnet test --filter Category=Unit

# Integration tests only
dotnet test --filter Category=Integration

# With coverage
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=lcov
```

### Health Check Endpoints
```bash
# Overall health
curl https://localhost:5001/health

# Readiness probe (K8s)
curl https://localhost:5001/health/ready

# Liveness probe (K8s)
curl https://localhost:5001/health/live
```

## 📚 Repository Pattern Structure

### Generic Repository (`IRepository<T>`)
- `GetByIdAsync(long id)`
- `GetAllAsync()`
- `FindAsync(Expression<Func<T, bool>> predicate)`
- `FirstOrDefaultAsync(Expression<Func<T, bool>> predicate)`
- `AddAsync(T entity)`
- `Update(T entity)`
- `Delete(T entity)`
- `ExistsAsync(Expression<Func<T, bool>> predicate)`

### Unit of Work (`IUnitOfWork`)
- `RealStateAgencies` - Repository accessor
- `SaveChangesAsync()` - Commit changes
- `BeginTransactionAsync()` - Start transaction
- `CommitTransactionAsync()` - Commit transaction
- `RollbackTransactionAsync()` - Rollback transaction

## 🔐 Features

### Core Functionality
- ✅ CRUD operations for Real State Agencies
- ✅ Soft delete implementation
- ✅ Transaction support via Unit of Work
- ✅ Entity relationships with EF Core
- ✅ Input validation
- ✅ Error handling and logging
- ✅ OpenAPI/Swagger documentation

### Authentication & Authorization
- ✅ JWT Bearer token authentication
- ✅ Client ID + Secret authentication
- ✅ API Key authentication (single-key)
- ✅ Token includes agency information (multi-tenant)
- ✅ Public onboarding endpoint
- ✅ Protected endpoints with `[Authorize]` attribute

### Multi-Tenancy
- ✅ `[RequireAgency]` attribute for tenant isolation
- ✅ Agency ID automatically extracted from JWT
- ✅ Data scoped by agency (prevents cross-tenant access)
- ✅ External ID support for WordPress integration
- ✅ Tenant-aware repositories

### WordPress Integration
- ✅ Complete onboarding endpoint
- ✅ External ID mapping (WordPress ↔ API)
- ✅ Client list endpoint for caching
- ✅ User meta integration support
- ✅ Comprehensive PHP code examples

## 📚 Additional Documentation

### 🎯 Getting Started
- **[QUICK_START.md](./QUICK_START.md)** - ⭐ Start here! Quick guide to run the project
- **[PROJECT_STATUS.txt](./PROJECT_STATUS.txt)** - Current project status and metrics

### 📖 API Documentation
- **[SWAGGER_GUIDE.md](./SWAGGER_GUIDE.md)** - ⭐ Interactive API testing with Swagger UI
- **[API_ENDPOINTS_REFERENCE.md](./API_ENDPOINTS_REFERENCE.md)** - Quick reference for all endpoints
- **[CLIENT_MANAGEMENT.md](./CLIENT_MANAGEMENT.md)** - Complete API endpoints documentation for client management

### 🔗 Integration Guides
- **[WORDPRESS_INTEGRATION.md](./WORDPRESS_INTEGRATION.md)** - Full PHP code examples for WordPress integration
- **[EXTERNAL_ID_GUIDE.md](./EXTERNAL_ID_GUIDE.md)** - Guide for using External IDs with WordPress
- **[ONBOARDING_EXAMPLE.md](./ONBOARDING_EXAMPLE.md)** - Complete onboarding workflow examples

### 🏗️ Architecture & Implementation
- **[MULTI_TENANT_SETUP.md](./MULTI_TENANT_SETUP.md)** - Multi-tenancy architecture and setup guide
- **[IMPLEMENTATION_SUMMARY.md](./IMPLEMENTATION_SUMMARY.md)** - Technical implementation details
- **[DELIVERY_SUMMARY.md](./DELIVERY_SUMMARY.md)** - Complete delivery report with metrics

### 🐳 Docker & Kubernetes
- **[DOCKER_KUBERNETES.md](./DOCKER_KUBERNETES.md)** - ⭐ Quick command reference
- **[KUBERNETES_DEPLOYMENT.md](./KUBERNETES_DEPLOYMENT.md)** - Complete Kubernetes deployment guide
- **[Dockerfile](./Livebbank.API/Dockerfile)** - Optimized multi-stage Dockerfile
- **[docker-compose.yml](./Docker/docker-compose.yml)** - Local development with Docker Compose

## 📄 License

This project is for educational/commercial purposes.
