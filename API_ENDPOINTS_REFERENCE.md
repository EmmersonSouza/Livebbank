# 📡 API Endpoints Reference - Livebbank

Referência rápida de todos os endpoints da API.

## 🔓 Endpoints Públicos (Sem Autenticação)

### 1. **Onboarding de Agência**
```http
POST /api/client/onboard
Content-Type: application/json
```

**Request Body:**
```json
{
  "agencyName": "string (obrigatório)",
  "cnpj": "string (obrigatório, 14 dígitos)",
  "email": "string (obrigatório)",
  "phone": "string (obrigatório)",
  "cep": "string (obrigatório)",
  "logradouro": "string (obrigatório)",
  "numero": "string (obrigatório)",
  "complemento": "string (opcional)",
  "bairro": "string (obrigatório)",
  "cidade": "string (obrigatório)",
  "uf": "string (obrigatório, 2 letras)",
  "externalId": "string (opcional, ID WordPress)",
  "clientName": "string (opcional)",
  "clientDescription": "string (opcional)"
}
```

**Success Response (200):**
```json
{
  "success": true,
  "message": "Agência registrada com sucesso! Guarde as credenciais em local seguro.",
  "data": {
    "agencyId": 1,
    "agencyUuid": "uuid",
    "externalId": "wp_123",
    "agencyName": "string",
    "cnpj": "string",
    "email": "string",
    "clientId": "client_...",
    "clientSecret": "secret_...",
    "apiKey": "lbb_...",
    "createdAt": "2025-10-11T00:00:00Z"
  }
}
```

**Error Responses:**
- `400 Bad Request` - Dados inválidos
- `409 Conflict` - CNPJ já existe

---

### 2. **Autenticação com API Key**
```http
POST /api/client/auth/apikey
Content-Type: application/json
```

**Request Body:**
```json
{
  "apiKey": "lbb_..."
}
```

**Success Response (200):**
```json
{
  "success": true,
  "message": "Autenticação realizada com sucesso",
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "tokenType": "Bearer",
    "expiresIn": 3600
  }
}
```

**Error Responses:**
- `404 Not Found` - API Key inválida

---

### 3. **Autenticação com Client ID + Secret**
```http
POST /api/auth/token
Content-Type: application/json
```

**Request Body:**
```json
{
  "clientId": "client_...",
  "clientSecret": "secret_..."
}
```

**Success Response (200):**
```json
{
  "success": true,
  "message": "Token gerado com sucesso",
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "tokenType": "Bearer",
    "expiresIn": 3600
  }
}
```

---

## 🔒 Endpoints Protegidos (Requerem JWT)

### Header Obrigatório
```http
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

---

### 4. **Registrar Novo Client (Agência Existente)**
```http
POST /api/client/register
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body:**
```json
{
  "name": "string (obrigatório)",
  "description": "string (opcional)",
  "realStateAgencyId": 1
}
```

**Success Response (200):**
```json
{
  "success": true,
  "data": {
    "clientId": "client_...",
    "clientSecret": "secret_...",
    "apiKey": "lbb_...",
    "name": "string",
    "realStateAgencyId": 1,
    "agencyName": "string"
  }
}
```

---

### 5. **Regenerar API Key**
```http
POST /api/client/regenerate-apikey
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body:**
```json
{
  "clientId": "client_...",
  "clientSecret": "secret_..."
}
```

**Success Response (200):**
```json
{
  "success": true,
  "data": {
    "clientId": "client_...",
    "clientSecret": "secret_...",
    "apiKey": "lbb_NEW_KEY...",
    "name": "string",
    "realStateAgencyId": 1,
    "agencyName": "string"
  }
}
```

---

### 6. **Regenerar Todas as Credenciais**
```http
POST /api/client/regenerate-credentials/{clientId}
Authorization: Bearer {token}
```

**Success Response (200):**
```json
{
  "success": true,
  "data": {
    "clientId": "client_SAME",
    "clientSecret": "secret_NEW...",
    "apiKey": "lbb_NEW...",
    "name": "string",
    "realStateAgencyId": 1,
    "agencyName": "string"
  }
}
```

---

### 7. **Listar Todos os Clients Ativos**
```http
GET /api/client/list
Authorization: Bearer {token}
```

⚠️ **ATENÇÃO:** Endpoint sensível! Retorna API Keys.

**Success Response (200):**
```json
{
  "success": true,
  "data": [
    {
      "id": 1,
      "clientId": "client_...",
      "name": "string",
      "realStateAgencyId": 1,
      "apiKey": "lbb_...",
      "isActive": true,
      "createdAt": "2025-10-11T00:00:00Z",
      "lastUsedAt": "2025-10-11T00:00:00Z"
    }
  ]
}
```

---

### 8. **Buscar Client por External ID**
```http
GET /api/client/external/{externalId}
Authorization: Bearer {token}
```

**Example:**
```http
GET /api/client/external/wp_123
```

**Success Response (200):**
```json
{
  "success": true,
  "data": {
    "id": 1,
    "clientId": "client_...",
    "name": "string",
    "realStateAgencyId": 1,
    "apiKey": "lbb_...",
    "isActive": true,
    "realStateAgency": {
      "id": 1,
      "externalId": "wp_123",
      "information": {
        "name": "Agência X",
        "cnpj": "12345678901234"
      }
    }
  }
}
```

---

### 9. **Buscar Client por Agency ID**
```http
GET /api/client/agency/{agencyId}
Authorization: Bearer {token}
```

**Success Response (200):**
```json
{
  "success": true,
  "data": {
    "id": 1,
    "clientId": "client_...",
    "name": "string",
    "realStateAgencyId": 1,
    "apiKey": "lbb_...",
    "isActive": true
  }
}
```

---

### 10. **Desativar Client**
```http
POST /api/client/deactivate/{clientId}
Authorization: Bearer {token}
```

**Success Response (200):**
```json
{
  "success": true,
  "message": "Cliente desativado com sucesso"
}
```

---

## 🏢 Endpoints de Agências

### 11. **Listar Todas as Agências**
```http
GET /api/realstateagency
Authorization: Bearer {token}
```

---

### 12. **Buscar Agência por ID**
```http
GET /api/realstateagency/{id}
Authorization: Bearer {token}
```

---

### 13. **Buscar Agência por UUID**
```http
GET /api/realstateagency/uuid/{uuid}
Authorization: Bearer {token}
```

---

### 14. **Buscar Agência por CNPJ**
```http
GET /api/realstateagency/cnpj/{cnpj}
Authorization: Bearer {token}
```

---

### 15. **Criar Agência**
```http
POST /api/realstateagency
Authorization: Bearer {token}
Content-Type: application/json
```

---

### 16. **Atualizar Agência**
```http
PUT /api/realstateagency/{id}
Authorization: Bearer {token}
Content-Type: application/json
```

---

### 17. **Deletar Agência (Soft Delete)**
```http
DELETE /api/realstateagency/{id}
Authorization: Bearer {token}
```

---

## 📊 Endpoints de Scoring (Multi-Tenant)

### 18. **Solicitar Análise de Crédito**
```http
POST /api/scoring/analise
Authorization: Bearer {token}
Content-Type: application/json
```

---

### 19. **Consultar Análise**
```http
GET /api/scoring/analise/{id}
Authorization: Bearer {token}
```

---

### 20. **Adicionar Requisitantes**
```http
POST /api/scoring/analise/{id}/adicionar-requisitantes
Authorization: Bearer {token}
Content-Type: application/json
```

---

### 21. **Listar Planos Disponíveis**
```http
GET /api/scoring/planos
Authorization: Bearer {token}
```

---

### 22. **Selecionar Plano**
```http
POST /api/scoring/selecionar-plano
Authorization: Bearer {token}
Content-Type: application/json
```

---

### 23. **Salvar Dados Complementares**
```http
POST /api/scoring/analise/{id}/dados-complementares
Authorization: Bearer {token}
Content-Type: application/json
```

---

## 🔑 Estrutura do JWT Token

Quando você autentica, recebe um JWT com as seguintes claims:

```json
{
  "client_id": "client_...",
  "agency_id": "1",
  "agency_name": "Nome da Agência",
  "iss": "Livebbank.API",
  "aud": "Livebbank.Client",
  "exp": 1234567890,
  "iat": 1234567890
}
```

---

## 📋 Códigos de Status HTTP

| Código | Significado |
|--------|-------------|
| `200 OK` | Sucesso |
| `201 Created` | Recurso criado com sucesso |
| `400 Bad Request` | Dados de entrada inválidos |
| `401 Unauthorized` | Token ausente ou inválido |
| `403 Forbidden` | Sem permissão para acessar |
| `404 Not Found` | Recurso não encontrado |
| `409 Conflict` | Conflito (ex: CNPJ duplicado) |
| `500 Internal Server Error` | Erro no servidor |

---

## 🔄 Fluxo Típico de Uso

### Cenário 1: WordPress Onboarding
```
1. WordPress chama POST /api/client/onboard
2. Recebe clientId, clientSecret e apiKey
3. Armazena credenciais no WordPress (user meta)
4. Para cada requisição:
   a. Chama POST /api/client/auth/apikey
   b. Recebe JWT token
   c. Usa token em endpoints protegidos
```

### Cenário 2: Sistema Existente
```
1. Sistema já tem agência cadastrada
2. Chama POST /api/client/register
3. Recebe credenciais
4. Autentica com POST /api/auth/token
5. Usa JWT em endpoints protegidos
```

---

## 🛡️ Segurança

### Endpoints Públicos
- ✅ `/api/client/onboard` - Sem auth (necessário para WordPress)
- ✅ `/api/client/auth/apikey` - Sem auth (troca ApiKey por JWT)
- ✅ `/api/auth/token` - Sem auth (troca Client ID/Secret por JWT)

### Endpoints Protegidos
- 🔒 Todos os outros endpoints requerem JWT válido
- 🔒 Multi-tenant: dados isolados por agência
- 🔒 `[RequireAgency]` valida agency_id no token

---

## 💡 Melhores Práticas

1. **Nunca exponha credenciais**
   - Não logue ApiKey, ClientSecret
   - Use HTTPS em produção
   - Armazene com segurança

2. **Regenere credenciais regularmente**
   - Use `/api/client/regenerate-apikey`
   - Atualize nos sistemas integrados

3. **Use External ID**
   - Facilita mapeamento WordPress ↔ API
   - Evita duplicação de dados

4. **Cache do token JWT**
   - Token válido por 60 minutos
   - Não solicite novo token a cada request
   - Renove próximo da expiração

5. **Validação de entrada**
   - API valida dados automaticamente
   - Retorna 400 com lista de erros

---

## 📚 Recursos Adicionais

- **Swagger UI:** `https://localhost:5001/swagger`
- **OpenAPI JSON:** `https://localhost:5001/swagger/v1/swagger.json`
- **Postman Collection:** (criar se necessário)

---

## 🧪 Testes com cURL

### Onboarding
```bash
curl -k -X POST https://localhost:5001/api/client/onboard \
  -H "Content-Type: application/json" \
  -d '{"agencyName":"Test","cnpj":"12345678901234",...}'
```

### Autenticação
```bash
curl -k -X POST https://localhost:5001/api/client/auth/apikey \
  -H "Content-Type: application/json" \
  -d '{"apiKey":"lbb_..."}'
```

### Endpoint Protegido
```bash
curl -k -X GET https://localhost:5001/api/client/external/wp_123 \
  -H "Authorization: Bearer eyJ..."
```

---

## 🎯 Rate Limiting (Futuro)

**Recomendações para produção:**
- Onboarding: 5 requisições/IP/hora
- Auth: 10 requisições/IP/minuto
- Endpoints protegidos: 100 requisições/token/minuto

---

**Última Atualização:** 11 de Outubro de 2025  
**Versão da API:** 1.0  
**Base URL Development:** `https://localhost:5001`
