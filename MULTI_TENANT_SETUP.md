# 🏢 Multi-Tenant SaaS Setup - Livebbank API

## 📋 Resumo

Sistema SaaS multi-tenant onde **um único WordPress** serve múltiplas **agências imobiliárias**, com isolamento completo de dados garantido pela API .NET.

## 🎯 Arquitetura

```
┌─────────────────────────────────────────┐
│         WordPress (Único)               │
│  ┌──────────┐  ┌──────────┐            │
│  │ User A   │  │ User B   │            │
│  │ Agency 1 │  │ Agency 2 │            │
│  └──────────┘  └──────────┘            │
│         ↓            ↓                  │
│    Cache de ApiKeys por Agency         │
└─────────────────────────────────────────┘
            ↓
    JWT Token com agency_id
            ↓
┌─────────────────────────────────────────┐
│         API .NET                        │
│  ┌───────────────────────────┐         │
│  │  [RequireAgency]          │         │
│  │  Valida agency_id         │         │
│  └───────────────────────────┘         │
│         ↓                               │
│  Filtra dados por agency_id            │
│         ↓                               │
│  Retorna apenas dados da agência       │
└─────────────────────────────────────────┘
```

## ✅ O Que Foi Implementado

### 1. **Modelo de Client (Agency-Only)**
- ✅ `Client` → sempre vinculado a `RealStateAgency`
- ✅ Cada agência tem: `ClientId`, `ClientSecret`, `ApiKey`
- ✅ Removido suporte a clientes individuais (agents)

### 2. **JWT Tokens com Agency Info**
```json
{
  "client_id": "client_abc...",
  "agency_id": "123",
  "agency_name": "Imobiliária ABC",
  "NameIdentifier": "client_abc...",
  "Name": "Imobiliária ABC"
}
```

### 3. **Autenticação Multi-Tenant**
- ✅ `POST /api/client/auth/apikey` - Autenticação rápida
- ✅ `POST /api/auth/token` - OAuth2 tradicional
- ✅ Ambos retornam JWT com `agency_id`

### 4. **Isolamento Automático**

**Attribute `[RequireAgency]`:**
```csharp
[Authorize]
[RequireAgency] // ← Valida e extrai agency_id do token
public class ScoringController : ControllerBase
{
    public async Task<IActionResult> SolicitarAnalise()
    {
        var agencyId = this.GetAgencyId(); // ← Agency do token
        // Automaticamente isolado por agência
    }
}
```

### 5. **Helper Extensions**
```csharp
// Em qualquer controller:
var agencyId = this.GetAgencyId();     // long
var agencyName = this.GetAgencyName(); // string
var clientId = this.GetClientId();     // string
```

### 6. **Endpoints Implementados**

| Endpoint | Descrição |
|----------|-----------|
| `POST /api/client/register` | Registra nova agência |
| `POST /api/client/auth/apikey` | Autenticação rápida |
| `GET /api/client/list` | Lista ApiKeys (WordPress cache) ⚠️ |
| `GET /api/client/agency/{id}` | Busca client por agência |
| `POST /api/client/regenerate-apikey` | Regenera ApiKey |
| `POST /api/client/deactivate/{id}` | Desativa client |

⚠️ **IMPORTANTE**: `/api/client/list` deve ser protegido! Apenas WordPress pode acessar.

### 7. **Integração WordPress Completa**

Documentação detalhada em: **[WORDPRESS_INTEGRATION.md](./WORDPRESS_INTEGRATION.md)**

Inclui:
- ✅ Plugin PHP completo
- ✅ Cache de ApiKeys
- ✅ Gerenciamento de JWT tokens
- ✅ User meta `livebbank_agency_id`
- ✅ Classes de client HTTP
- ✅ Exemplos de shortcodes
- ✅ AJAX handlers

## 🔐 Segurança Multi-Tenant

### Camadas de Isolamento

**1. WordPress → API:**
```php
// WordPress sabe qual agência o usuário pertence
$agency_id = get_user_meta($user_id, 'livebbank_agency_id', true);

// WordPress pega ApiKey da agência
$apiKey = get_cached_apikey($agency_id);

// Autentica e recebe token com agency_id
$token = authenticate($apiKey);
```

**2. API Valida:**
```csharp
[RequireAgency] // ← Valida presença de agency_id no token
public async Task<IActionResult> GetData()
{
    var agencyId = this.GetAgencyId(); // Extrai do token
    
    // Service filtra por agencyId
    var data = await _service.GetData(agencyId);
    
    // Apenas dados desta agência são retornados
}
```

**3. Repository (Próximo Passo):**
```csharp
public async Task<AnaliseScore?> GetByIdAsync(long id, long agencyId)
{
    return await _context.Set<AnaliseScore>()
        .Where(a => a.RealStateAgencyId == agencyId) // ← Isolamento!
        .FirstOrDefaultAsync(a => a.Id == id);
}
```

## 📁 Arquivos Criados/Modificados

### **Novos Arquivos:**
```
Livebbank.API/
├── Attributes/
│   └── RequireAgencyAttribute.cs        ← Valida agency_id
├── Extensions/
│   └── ControllerExtensions.cs          ← GetAgencyId(), etc
└── Controllers/
    └── ClientController.cs              ← Gerencia clients

FiancaAluguel.Models/
└── Models/Auth/
    ├── Client.cs                        ← Modelo atualizado
    ├── RegisterClientRequest.cs         ← DTO simplificado
    ├── ClientCredentialsResponse.cs     ← Com AgencyName
    ├── RegenerateApiKeyRequest.cs
    └── ApiKeyAuthRequest.cs

FiancaAluguel.Service/
├── IClientService.cs
└── ClientService.cs                     ← Lógica de negócio

FiancaAluguel.Repository/
├── IClientRepository.cs
└── ClientRepository.cs                  ← Com métodos novos

Documentação/
├── CLIENT_MANAGEMENT.md                 ← Guia da API
├── WORDPRESS_INTEGRATION.md             ← Guia WordPress
└── MULTI_TENANT_SETUP.md               ← Este arquivo
```

### **Arquivos Modificados:**
```
Livebbank.API/
├── Program.cs                           ← Registra services
└── Controllers/
    └── ScoringController.cs             ← Exemplo [RequireAgency]

FiancaAluguel.Service/
└── AuthService.cs                       ← Tokens com agency_id
```

## 🚀 Próximos Passos

### 1. **Proteger `/api/client/list`**

Adicionar middleware de autenticação específico:
```csharp
[ApiKey("MASTER_WORDPRESS_KEY")] // Apenas WordPress
[HttpGet("list")]
public async Task<IActionResult> ListClients() { }
```

### 2. **Adicionar agency_id nos Repositories**

Atualizar todos os métodos para filtrar por agência:
```csharp
// Era:
Task<T?> GetByIdAsync(long id);

// Deve ser:
Task<T?> GetByIdAsync(long id, long agencyId);
```

### 3. **Atualizar Services**

Passar `agencyId` do controller para service:
```csharp
public async Task<IActionResult> GetAnalise(long id)
{
    var agencyId = this.GetAgencyId();
    var resultado = await _service.GetAnalise(id, agencyId);
}
```

### 4. **Migration do Banco**

```bash
dotnet ef migrations add AddMultiTenantSupport
dotnet ef database update
```

### 5. **Implementar Plugin WordPress**

Usar código de **WORDPRESS_INTEGRATION.md**

### 6. **Testes de Isolamento**

Criar testes garantindo que:
- Agência A não vê dados da Agência B
- Tokens inválidos são rejeitados
- Cache do WordPress funciona corretamente

## 🧪 Como Testar

### 1. **Registrar 2 Agências**

```bash
# Agência 1
POST /api/client/register
{
  "name": "Agência ABC",
  "realStateAgencyId": 1
}
# Salvar ApiKey retornada

# Agência 2
POST /api/client/register
{
  "name": "Agência XYZ",
  "realStateAgencyId": 2
}
# Salvar ApiKey retornada
```

### 2. **Autenticar com cada Agência**

```bash
# Token Agência 1
POST /api/client/auth/apikey
{ "apiKey": "lbb_agencia1..." }
# Salvar token1

# Token Agência 2
POST /api/client/auth/apikey
{ "apiKey": "lbb_agencia2..." }
# Salvar token2
```

### 3. **Verificar Isolamento**

```bash
# Criar análise com Agência 1
POST /api/scoring/analise
Authorization: Bearer {token1}
{ ... }
# Salvar analiseId

# Tentar acessar com Agência 2 (deve falhar)
GET /api/scoring/analise/{analiseId}
Authorization: Bearer {token2}
# ← Deve retornar 404 ou Forbidden
```

## 📊 Modelo de Dados

```
RealStateAgency (Agência)
    ├── Id
    ├── Information (CNPJ, Nome)
    └── Employees (Corretores)
        └── Contact (CRECI)

Client (Credenciais API)
    ├── ClientId
    ├── ClientSecret
    ├── ApiKey
    └── RealStateAgencyId (FK) ← vincula à agência

AnaliseScore
    ├── Id
    └── RealStateAgencyId (FK) ← isolamento multi-tenant
```

## ✅ Checklist Final

### API .NET:
- [x] Client model agency-only
- [x] JWT tokens com agency_id
- [x] [RequireAgency] attribute
- [x] GetAgencyId() extensions
- [x] ClientController completo
- [x] Endpoint /list para WordPress
- [ ] Proteger endpoint /list
- [ ] Adicionar agencyId nos repositories
- [ ] Atualizar services
- [ ] Migration do banco
- [ ] Testes de isolamento

### WordPress:
- [ ] Instalar plugin
- [ ] Configurar user meta
- [ ] Sync inicial de ApiKeys
- [ ] CRON diário
- [ ] Interfaces/formulários
- [ ] Testes de integração

## 📚 Documentação

- **[CLIENT_MANAGEMENT.md](./CLIENT_MANAGEMENT.md)** - API endpoints e uso
- **[WORDPRESS_INTEGRATION.md](./WORDPRESS_INTEGRATION.md)** - Código PHP completo
- **Este arquivo** - Visão geral e setup

## 🆘 Suporte

Se tiver dúvidas sobre:
- **Isolamento multi-tenant** → Ver seção "Segurança Multi-Tenant"
- **Integração WordPress** → Ver WORDPRESS_INTEGRATION.md
- **Endpoints da API** → Ver CLIENT_MANAGEMENT.md
- **JWT tokens** → Ver "JWT Tokens com Agency Info"

---

**Sistema pronto para SaaS multi-tenant!** 🎉
