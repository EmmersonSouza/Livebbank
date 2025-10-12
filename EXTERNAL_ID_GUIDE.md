# 🔗 Guia de External ID (WordPress Integration)

## 📌 Problema

WordPress tem seus próprios IDs para agências (ex: `wordpress_agency_id = 456`), mas a API .NET gera seus próprios IDs (`agencyId = 123`). Como fazer a ponte entre eles?

## ✅ Solução: External ID

Agora a API suporta **External ID** - você pode enviar o ID do WordPress durante o onboarding e a API armazena esse mapeamento.

---

## 🚀 Como Usar

### 1️⃣ Durante o Onboarding

WordPress envia seu próprio ID no campo `externalId`:

```php
<?php
// ID da agência no WordPress
$wordpress_agency_id = 456;

$response = wp_remote_post('https://api.livebbank.com.br/api/client/onboard', [
    'body' => json_encode([
        'agencyName' => 'Imobiliária Silva',
        'cnpj' => '12345678901234',
        'email' => 'contato@silva.com',
        'phone' => '11987654321',
        'cep' => '01234567',
        'logradouro' => 'Rua das Flores',
        'numero' => '123',
        'bairro' => 'Centro',
        'cidade' => 'São Paulo',
        'uf' => 'SP',
        
        // ⭐ NOVO: Enviar o ID do WordPress
        'externalId' => (string)$wordpress_agency_id
    ])
]);

$body = json_decode(wp_remote_retrieve_body($response), true);

// Response contém:
// {
//   "agencyId": 123,              ← ID da API .NET
//   "externalId": "456",          ← ID do WordPress (retornado de volta)
//   "apiKey": "lbb_...",
//   ...
// }
```

### 2️⃣ Buscar Credenciais Usando External ID

Agora WordPress pode buscar usando **SEU próprio ID**:

```php
<?php
$wordpress_agency_id = 456;

$response = wp_remote_get(
    "https://api.livebbank.com.br/api/client/external/{$wordpress_agency_id}",
    [
        'headers' => [
            'Accept' => 'application/json'
        ]
    ]
);

$body = json_decode(wp_remote_retrieve_body($response), true);

if ($body['success']) {
    $client = $body['data'];
    $api_key = $client['apiKey'];
    $agency_id = $client['realStateAgencyId'];
    
    // Usar apiKey para autenticar
}
```

---

## 📊 Comparação: Com vs Sem External ID

### ❌ SEM External ID (Antigo)

```php
// WordPress precisa mapear IDs manualmente
$wordpress_id = 456;

// 1. Onboarding
$result = onboard_agency($data);
$api_agency_id = $result['agencyId']; // 123

// 2. Salvar mapeamento no WordPress
update_post_meta($wordpress_id, 'api_agency_id', $api_agency_id);

// 3. Quando precisar usar
$api_agency_id = get_post_meta($wordpress_id, 'api_agency_id', true);
GET /api/client/agency/{$api_agency_id}
```

### ✅ COM External ID (Novo)

```php
// WordPress usa diretamente seu próprio ID
$wordpress_id = 456;

// 1. Onboarding (envia externalId)
$result = onboard_agency($data, $wordpress_id);

// 2. Quando precisar usar (usa WordPress ID diretamente!)
GET /api/client/external/{$wordpress_id}
```

**Muito mais simples!** 🎉

---

## 🎯 Endpoints Disponíveis

### 1. Onboard com External ID

```http
POST /api/client/onboard
```

```json
{
  "agencyName": "Imobiliária Silva",
  "cnpj": "12345678901234",
  "email": "contato@silva.com",
  "phone": "11987654321",
  "cep": "01234567",
  "logradouro": "Rua das Flores",
  "numero": "123",
  "bairro": "Centro",
  "cidade": "São Paulo",
  "uf": "SP",
  "externalId": "456"  // ← ID do WordPress
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "agencyId": 123,
    "externalId": "456",  // ← Retorna de volta
    "apiKey": "lbb_...",
    ...
  }
}
```

### 2. Buscar por External ID

```http
GET /api/client/external/{externalId}
```

**Exemplo:**
```http
GET /api/client/external/456
```

**Response:**
```json
{
  "success": true,
  "data": {
    "id": 1,
    "clientId": "client_...",
    "apiKey": "lbb_...",
    "realStateAgencyId": 123,
    "realStateAgency": {
      "id": 123,
      "externalId": "456",  // ← ID do WordPress
      "information": {
        "name": "Imobiliária Silva",
        "cnpj": "12345678901234"
      }
    }
  }
}
```

### 3. Buscar por Agency ID (API)

```http
GET /api/client/agency/{agencyId}
```

**Exemplo:**
```http
GET /api/client/agency/123
```

Mesma resposta, mas usa o ID gerado pela API.

---

## 💡 Casos de Uso

### Caso 1: WordPress Gerencia Agências

```php
<?php
/**
 * Quando criar agência no WordPress, fazer onboarding na API
 */
add_action('wp_insert_post', function($post_id, $post) {
    if ($post->post_type !== 'agency') return;
    
    // Dados da agência do WordPress
    $agency_data = get_post_meta($post_id);
    
    // Fazer onboarding na API usando WordPress ID
    $result = livebbank_onboard_agency([
        'agencyName' => $agency_data['name'],
        'cnpj' => $agency_data['cnpj'],
        // ... outros campos
        'externalId' => (string)$post_id  // ← ID do post WordPress
    ]);
    
    // Salvar apenas o apiKey (não precisa salvar agencyId)
    update_post_meta($post_id, 'livebbank_api_key', $result['apiKey']);
}, 10, 2);

/**
 * Quando usuário de uma agência fizer login
 */
add_action('wp_login', function($user_login, $user) {
    $agency_post_id = get_user_meta($user->ID, 'agency_id', true);
    
    // Buscar credenciais usando WordPress ID diretamente
    $client = livebbank_get_client_by_external_id($agency_post_id);
    
    // Autenticar na API
    $token = livebbank_authenticate($client['apiKey']);
    
    // Salvar token na sessão
    wp_set_auth_cookie($user->ID);
    set_transient('livebbank_token_' . $user->ID, $token, 50 * MINUTE_IN_SECONDS);
}, 10, 2);
```

### Caso 2: Multi-Sistema

Se você tem múltiplos sistemas (WordPress + outro CRM):

```php
// Sistema 1: WordPress
$externalId = "wp_456";

// Sistema 2: CRM Custom
$externalId = "crm_789";

// API armazena ambos
```

### Caso 3: Migração de Sistema

Se trocar de WordPress ou sistema:

```php
// Antigo ID
$old_external_id = "wp_456";

// Buscar agência
$client = GET /api/client/external/wp_456

// Atualizar external_id via API (endpoint futuro)
PUT /api/realstateagency/{client.agencyId}
{ "externalId": "new_system_789" }
```

---

## 🔄 Fluxo Completo

```
WordPress cria agência (ID: 456)
  ↓
WordPress: POST /api/client/onboard
  { ..., "externalId": "456" }
  ↓
API cria:
  - RealStateAgency (id: 123, externalId: "456")
  - Client (apiKey: "lbb_...")
  ↓
WordPress recebe:
  { "agencyId": 123, "externalId": "456", "apiKey": "lbb_..." }
  ↓
WordPress salva apenas apiKey
  ↓
Quando usuário da agência 456 faz login:
  ↓
WordPress: GET /api/client/external/456
  ↓
Recebe apiKey
  ↓
WordPress: POST /api/client/auth/apikey
  { "apiKey": "lbb_..." }
  ↓
Recebe JWT token com agency_id = 123
  ↓
WordPress usa token nas chamadas
```

---

## 📝 Código Completo WordPress

```php
<?php
/**
 * Buscar client usando External ID do WordPress
 */
function livebbank_get_client_by_external_id($wordpress_agency_id) {
    $response = wp_remote_get(
        "https://api.livebbank.com.br/api/client/external/{$wordpress_agency_id}",
        [
            'headers' => ['Accept' => 'application/json'],
            'timeout' => 15
        ]
    );
    
    if (is_wp_error($response)) {
        return null;
    }
    
    $body = json_decode(wp_remote_retrieve_body($response), true);
    
    return $body['success'] ? $body['data'] : null;
}

/**
 * Onboarding com External ID
 */
function livebbank_onboard_with_external_id($agency_data, $wordpress_id) {
    $response = wp_remote_post(
        'https://api.livebbank.com.br/api/client/onboard',
        [
            'headers' => [
                'Content-Type' => 'application/json',
                'Accept' => 'application/json'
            ],
            'body' => json_encode(array_merge($agency_data, [
                'externalId' => (string)$wordpress_id
            ])),
            'timeout' => 30
        ]
    );
    
    if (is_wp_error($response)) {
        return ['success' => false, 'message' => $response->get_error_message()];
    }
    
    return json_decode(wp_remote_retrieve_body($response), true);
}

/**
 * Obter ApiKey de uma agência WordPress
 */
function livebbank_get_apikey($wordpress_agency_id) {
    $client = livebbank_get_client_by_external_id($wordpress_agency_id);
    return $client ? $client['apiKey'] : null;
}

/**
 * Uso simples
 */
$wordpress_agency_id = 456;
$apikey = livebbank_get_apikey($wordpress_agency_id);

if ($apikey) {
    $token = livebbank_authenticate($apikey);
    // Usar token...
}
```

---

## ✅ Vantagens

1. **Simplicidade** - WordPress usa seus próprios IDs
2. **Sem mapeamento manual** - API faz o mapeamento automaticamente
3. **Flexível** - Suporta qualquer formato de External ID (string)
4. **Retrocompatível** - External ID é opcional
5. **Multi-sistema** - Diferentes sistemas podem usar diferentes External IDs

---

## ⚠️ Notas Importantes

1. **External ID é opcional** - Se não enviar, funciona normalmente
2. **Formato livre** - Pode ser número, string, UUID, qualquer coisa (max 100 chars)
3. **Não precisa ser único globalmente** - Mas recomendado usar um prefixo (ex: "wp_456")
4. **Caso de uso principal** - Integração WordPress ou outros sistemas externos

---

## 🔧 Migration Necessária

Adicione a coluna `ExternalId` na tabela `RealStateAgency`:

```bash
dotnet ef migrations add AddExternalIdToRealStateAgency
dotnet ef database update
```
