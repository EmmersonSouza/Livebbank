# Client Management System

## Overview

The Livebbank API includes a comprehensive client management system for **Real State Agencies** in a **SaaS multi-tenant** architecture. The system is designed to work with a **single WordPress application** that serves multiple agencies, where WordPress handles user authentication and the .NET API provides business logic with strict tenant isolation.

## Business Model

- **SaaS Multi-Tenant** - One application serves multiple real estate agencies
- **Clients = Real State Agencies** - Each agency is a client with unique credentials
- **WordPress Integration** - WordPress manages users and authenticates them with the API
- **Agency-Scoped Tokens** - All JWT tokens include agency information (`agency_id`, `agency_name`) for automatic tenant isolation
- **Agents are Employees** - Real estate agents are employees of agencies and use the agency's credentials via WordPress

## WordPress Integration

This API is designed to work with a **single WordPress installation** serving all agencies. See [WORDPRESS_INTEGRATION.md](./WORDPRESS_INTEGRATION.md) for complete integration guide with PHP code examples.

## Authentication Methods

### Method 1: ClientId + ClientSecret (Traditional OAuth2)
Use the existing `/api/auth/token` endpoint:

```json
POST /api/auth/token
{
  "clientId": "client_abc123...",
  "clientSecret": "XyZ9#pQr..."
}
```

### Method 2: API Key (Simple & Fast)
Use the new `/api/client/auth/apikey` endpoint:

```json
POST /api/client/auth/apikey
{
  "apiKey": "lbb_abc123def456..."
}
```

Both methods return a JWT token for subsequent API calls.

## API Endpoints

### 1. Register a Client

**Endpoint:** `POST /api/client/register`
**Request:**
```json
{
  "name": "Imobiliária Silva & Santos - API Client",
  "description": "Cliente API para integração com sistema interno",
  "data": {
    "agencyId": 123,
    "agencyUuid": "550e8400-e29b-41d4-a716-446655440000",
    "externalId": "456",  // ID do WordPress (se enviado)
    "agencyName": "Imobiliária Silva & Santos",
    "cnpj": "12345678901234",
    "email": "contato@imobiliariasilva.com.br",
    "clientId": "client_1a2b3c4d5e6f7g8h9i0j...",
    "clientSecret": "Xy9#pQrSt@UV7wXyZ2aBcD...",
    "apiKey": "lbb_1a2b3c4d5e6f7g8h9i0j1k2l3m4n5o6p7q8r9s0t1u2v3w4x5y6z...",
    "createdAt": "2025-10-11T16:05:54Z",
    "warningMessage": "⚠️ IMPORTANTE: Guarde estas credenciais em local seguro! Elas não serão exibidas novamente."
  }
⚠️ **IMPORTANT:** Save all three credentials immediately! They won't be shown again.

---

### 3. Regenerate API Key

**Endpoint:** `POST /api/client/regenerate-apikey`

Use this when you want a new API key but keep the same `ClientId` and `ClientSecret`.

**Request:**
```json
{
  "clientId": "client_1a2b3c4d5e6f7g8h9i0j...",
  "clientSecret": "Xy9#pQrSt@UV7wXyZ2aBcD..."
}
```

**Response:**
```json
{
  "success": true,
  "message": "ApiKey regenerada com sucesso",
  "data": {
    "clientId": "client_1a2b3c4d5e6f7g8h9i0j...",
    "clientSecret": "Xy9#pQrSt@UV7wXyZ2aBcD...",
    "apiKey": "lbb_NEW_KEY_HERE...",
    "name": "Imobiliária Silva & Santos - API Client",
    "realStateAgencyId": 123,
    "agencyName": "Imobiliária Silva & Santos",
    "createdAt": "2025-10-11T16:05:54Z"
  }
}
```

---

### 4. Regenerate All Credentials

**Endpoint:** `POST /api/client/regenerate-credentials/{clientId}`

⚠️ **WARNING:** This regenerates both `ClientSecret` AND `ApiKey`. All existing tokens will be invalidated!

**Request:** `POST /api/client/regenerate-credentials/client_1a2b3c4d5e6f7g8h9i0j...`

**Response:**
```json
{
  "success": true,
  "message": "Credenciais regeneradas com sucesso. Guarde em local seguro!",
  "data": {
    "clientId": "client_1a2b3c4d5e6f7g8h9i0j...",
    "clientSecret": "NEW_SECRET_HERE...",
    "apiKey": "lbb_NEW_KEY_HERE...",
    "name": "Imobiliária Silva & Santos - API Client",
    "realStateAgencyId": 123,
    "agencyName": "Imobiliária Silva & Santos",
    "createdAt": "2025-10-11T16:05:54Z"
  }
}
```

---

### 5. Authenticate with API Key

**Endpoint:** `POST /api/client/auth/apikey`

The easiest way to get a JWT token!

**Request:**
```json
{
  "apiKey": "lbb_1a2b3c4d5e6f7g8h9i0j1k2l3m4n5o6p7q8r9s0t1u2v3w4x5y6z..."
}
```

**Response:**
```json
{
  "success": true,
  "message": "Autenticação realizada com sucesso",
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "tokenType": "Bearer",
    "expiresIn": 3600,
    "expiresAt": "2025-10-11T17:05:54Z",
    "claims": {
      "client_id": "client_...",
      "agency_id": "123",
      "agency_name": "Imobiliária Silva & Santos"
    }
  }
}
```

---

### 6. List All Active Clients

**Endpoint:** `GET /api/client/list`

⚠️ **ATENÇÃO**: Este endpoint deve ser **fortemente protegido**! Expõe ApiKeys de todas as agências. Use apenas internamente pelo WordPress.

**Proteção Recomendada:**
- API Key master diferente
- IP Whitelist (apenas servidor WordPress)
- Basic Auth

**Response:**
```json
{
  "success": true,
  "message": "10 clientes encontrados",
  "data": [
    {
      "clientId": "client_...",
      "apiKey": "lbb_...",
      "name": "Imobiliária ABC - API Client",
      "realStateAgencyId": 123,
      "agencyName": "Imobiliária ABC",
      "agencyCnpj": "12345678901234",
      "isActive": true,
      "createdAt": "2025-10-11T16:05:54Z"
    },
    {
      "clientId": "client_...",
      "apiKey": "lbb_...",
      "name": "Imobiliária XYZ - API Client",
      "realStateAgencyId": 456,
      "agencyName": "Imobiliária XYZ",
      "agencyCnpj": "98765432109876",
      "isActive": true,
      "createdAt": "2025-10-11T17:10:20Z"
    }
  ]
}
```

**Uso no WordPress:**
- WordPress faz cache desta lista (transient)
- Atualiza diariamente via CRON
- Mapeia `agency_id` → `apiKey` em memória
- Quando usuário loga, WordPress pega ApiKey da sua agência

---

### 7. Get Client by External ID ⭐ **WORDPRESS**

**Endpoint:** `GET /api/client/external/{externalId}`

Busca cliente usando o **ID do WordPress** ou outro sistema externo. Muito útil para integração!

**Example:** `GET /api/client/external/456`

**Response:**
```json
{
  "success": true,
  "message": "Cliente encontrado com sucesso",
  "data": {
    "id": 1,
    "clientId": "client_...",
    "name": "Imobiliária Silva & Santos - API Client",
    "realStateAgencyId": 123,
    "apiKey": "lbb_...",
    "isActive": true,
    "realStateAgency": {
      "id": 123,
      "externalId": "456",  // ← ID do WordPress
      "information": {
        "name": "Imobiliária Silva & Santos",
        "cnpj": "12345678901234",
        "email": "contato@imobiliaria.com.br"
      }
    }
  }
}
```

**Uso no WordPress:**
```php
$wordpress_agency_id = 456;
$client = GET /api/client/external/{$wordpress_agency_id}
// Retorna apiKey sem precisar mapear IDs!
```

---

### 8. Get Client by Agency ID

**Endpoint:** `GET /api/client/agency/{agencyId}`

**Example:** `GET /api/client/agency/123`

**Response:**
```json
{
  "success": true,
  "message": "Cliente encontrado com sucesso",
  "data": {
    "id": 1,
    "clientId": "client_...",
    "name": "Imobiliária Silva & Santos - API Client",
    "realStateAgencyId": 123,
    "apiKey": "lbb_...",
    "isActive": true,
    "realStateAgency": {
      "id": 123,
      "information": {
        "agencyName": "Imobiliária Silva & Santos",
        "cnpj": "12345678901234",
        "email": "contato@imobiliariasilva.com.br",
        "phone": "11987654321",
        "cep": "01234567",
        "logradouro": "Rua das Flores",
        "numero": "123",
        "complemento": "Sala 45",
        "bairro": "Centro",
        "cidade": "São Paulo",
        "uf": "SP",
        "externalId": "456",  // OPCIONAL: ID do WordPress/outro sistema
        "clientName": "Imobiliária Silva - API",
        "clientDescription": "Cliente API principal"
      }
    }
---

### 9. Deactivate Client

**Endpoint:** `POST /api/client/deactivate/{clientId}`

**Example:** `POST /api/client/deactivate/client_1a2b3c4d5e6f7g8h9i0j...`

**Response:**
```json
{
  "success": true,
  "message": "Cliente desativado com sucesso",
  "data": {
    "clientId": "client_1a2b3c4d5e6f7g8h9i0j...",
    "isActive": false
  }
}
```

---

## Usage Workflow (WordPress Integration)

### Onboarding a New Agency

**⭐ FLUXO SIMPLIFICADO (Recomendado):**

1. **WordPress/Frontend chama** `POST /api/client/onboard` com dados completos
   - Cria agência + credenciais em uma chamada
   - Retorna `agencyId` + `clientId` + `clientSecret` + `apiKey`
2. **WordPress salva** as credenciais localmente
3. **WordPress syncs** all ApiKeys via `/api/client/list` (daily CRON)
4. **Create WordPress users** for agency employees
5. **Set user meta** `livebbank_agency_id` for each user
6. **User logs into WordPress**
7. **WordPress authenticates** with API using agency's ApiKey
8. **WordPress receives JWT token** with `agency_id` embedded
9. **WordPress makes API calls** on behalf of user with JWT token
10. **API validates** `agency_id` in token and returns isolated data

### Multi-Tenant Isolation

```
User logs in WordPress
  ↓ (WordPress knows: user belongs to agency_id = 123)
WordPress fetches agency's ApiKey from cache
  ↓
WordPress: POST /api/client/auth/apikey { "apiKey": "lbb_..." }
  ↓
API returns JWT with claims: { "agency_id": "123", "agency_name": "..." }
  ↓
WordPress: GET /api/scoring/analise/456
  ↓ (Authorization: Bearer TOKEN)
API validates:
  - Token is valid? ✓
  - Has agency_id claim? ✓ (123)
  - [RequireAgency] attribute extracts agency_id
  ↓
Controller: this.GetAgencyId() → 123
  ↓
Service filters data by agency_id = 123
  ↓
Returns ONLY data from agency 123
```

### Agency Employees (Real Estate Agents)

- Agents are **WordPress users** with `livebbank_agency_id` meta
- Agents can have CRECI numbers stored in Employee table
- **Agents never see or handle API credentials**
- WordPress handles all API authentication transparently
- All operations automatically scoped to agent's agency

---

## Security Best Practices

1. **Never** commit credentials to version control
2. **Store** `ClientSecret` and `ApiKey` in secure environment variables
3. **Use API Key** for simple integrations, `ClientId + Secret` for OAuth2 flows
4. **Regenerate credentials** immediately if compromised
5. **Deactivate clients** that are no longer in use
6. **Tokens expire** after the configured time (default: 60 minutes)

---

## Database Changes

### Updated `Client` Table
- `RealStateAgencyId` (required foreign key) - Links client to agency
- `ApiKey` (unique, indexed) - Single-key authentication
- Removed `ClientType` enum (agencies only now)
- Removed `EmployeeId` foreign key

### Updated `EmployeeContact` Table
- `Creci` (string, nullable) - Real estate broker license number for identification

### JWT Token Claims
All tokens now include:
- `client_id` - The API client identifier
- `agency_id` - The agency's database ID
- `agency_name` - The agency's name
- `NameIdentifier` - Set to client_id
- `Name` - Set to agency_name

---

## Migration Required

After pulling these changes, run the database migration:

```bash
dotnet ef migrations add AddClientManagementSystem
dotnet ef database update
```

---

## Examples

### Quick Start with API Key (Postman/cURL)

```bash
# 1. Register client
curl -X POST http://localhost:8080/api/client/register \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Test Agency",
    "clientType": 1,
    "realStateAgencyId": 1
  }'

# Save the apiKey from response

# 2. Authenticate
curl -X POST http://localhost:8080/api/client/auth/apikey \
  -H "Content-Type: application/json" \
  -d '{
    "apiKey": "lbb_your_api_key_here"
  }'

# 3. Use the token
curl -X GET http://localhost:8080/api/scoring/something \
  -H "Authorization: Bearer YOUR_JWT_TOKEN_HERE"
```

---

## Error Handling

All endpoints return consistent error responses:

```json
{
  "success": false,
  "message": "Error description",
  "statusCode": 400,
  "errors": ["Detailed error 1", "Detailed error 2"]
}
```

Common status codes:
- `400` - Bad Request (invalid data)
- `401` - Unauthorized (invalid credentials)
- `404` - Not Found (client/entity doesn't exist)
- `409` - Conflict (client already registered for this entity)
- `500` - Internal Server Error
