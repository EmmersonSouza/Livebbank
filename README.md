# Livebbank - Real Estate Agency Management API

A .NET 9 Web API for managing real estate agencies using PostgreSQL with Entity Framework Core, implementing the Repository Pattern and Unit of Work.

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

## 📦 Technologies

- **.NET 9.0**
- **PostgreSQL** (via Npgsql.EntityFrameworkCore.PostgreSQL)
- **Entity Framework Core 9.0.9**
- **ASP.NET Core Web API**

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

### RealStateAgency Controller (`/api/RealStateAgency`)

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/RealStateAgency` | Get all agencies |
| GET | `/api/RealStateAgency/{id}` | Get agency by ID |
| GET | `/api/RealStateAgency/cnpj/{cnpj}` | Get agency by CNPJ |
| POST | `/api/RealStateAgency` | Create new agency |
| PUT | `/api/RealStateAgency/{id}` | Update agency |
| DELETE | `/api/RealStateAgency/{id}` | Delete agency (soft delete) |

## ⚙️ Configuration

### Connection String
Update `appsettings.json` or `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=livebbank_db;Username=postgres;Password=your_password;Port=5432"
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

### 1. Install .NET 9 SDK
Ensure you have .NET 9 SDK installed.

### 2. Update Connection String
Edit `appsettings.Development.json` with your PostgreSQL credentials.

### 3. Create Database Migration
```bash
dotnet ef migrations add InitialCreate --project FiancaAluguel.DataAccess --startup-project Livebbank.API
```

### 4. Update Database
```bash
dotnet ef database update --project FiancaAluguel.DataAccess --startup-project Livebbank.API
```

### 5. Run the API
```bash
cd Livebbank.API
dotnet run
```

The API will be available at:
- HTTPS: `https://localhost:5001`
- HTTP: `http://localhost:5000`

## 📝 Example Request

### Create RealStateAgency
```json
POST /api/RealStateAgency
{
  "information": {
    "name": "Imobiliária ABC",
    "cnpj": "12345678901234",
    "email": "contato@imobiliariabc.com",
    "phone": "+5511999999999"
  },
  "address": {
    "street": "Rua das Flores",
    "number": "123",
    "complement": "Sala 101",
    "city": "São Paulo",
    "state": "SP",
    "zipCode": "01234-567",
    "country": "Brasil"
  }
}
```

## 🧪 Testing

Access the OpenAPI documentation when running in Development mode:
- Swagger UI: `https://localhost:5001/openapi`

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

- ✅ CRUD operations for Real State Agencies
- ✅ Soft delete implementation
- ✅ Transaction support via Unit of Work
- ✅ Entity relationships with EF Core
- ✅ Input validation
- ✅ Error handling and logging
- ✅ OpenAPI/Swagger documentation

## 📄 License

This project is for educational/commercial purposes.
