# Integração WordPress + API .NET

## 📋 Visão Geral

Esta documentação explica como integrar o **WordPress (único)** com a **API .NET** para servir múltiplas agências imobiliárias em um modelo SaaS multi-tenant.

## 🏗️ Arquitetura

```
WordPress (Único)
├── Usuários de múltiplas agências
├── User Meta: agency_id (identifica a agência do usuário)
├── Cache: ApiKeys de todas as agências
└── Faz chamadas à API .NET em nome do usuário
    ↓
API .NET
├── Valida JWT token
├── Extrai agency_id do token
└── Retorna dados isolados por agência
```

## 🔑 Fluxo de Autenticação

### Passo 1: Setup Inicial no WordPress

```php
<?php
/**
 * Plugin Name: Livebbank API Integration
 * Description: Integração com API Livebbank para análise de score
 */

// 1. Criar campo personalizado para usuários armazenarem agency_id
add_action('show_user_profile', 'livebbank_add_agency_field');
add_action('edit_user_profile', 'livebbank_add_agency_field');

function livebbank_add_agency_field($user) {
    $agency_id = get_user_meta($user->ID, 'livebbank_agency_id', true);
    ?>
    <h3>Livebbank - Dados da Agência</h3>
    <table class="form-table">
        <tr>
            <th><label for="livebbank_agency_id">ID da Agência</label></th>
            <td>
                <input type="number" 
                       name="livebbank_agency_id" 
                       id="livebbank_agency_id" 
                       value="<?php echo esc_attr($agency_id); ?>" 
                       class="regular-text" />
                <p class="description">ID da agência imobiliária deste usuário</p>
            </td>
        </tr>
    </table>
    <?php
}

add_action('personal_options_update', 'livebbank_save_agency_field');
add_action('edit_user_profile_update', 'livebbank_save_agency_field');

function livebbank_save_agency_field($user_id) {
    if (!current_user_can('edit_user', $user_id)) {
        return false;
    }
    update_user_meta($user_id, 'livebbank_agency_id', $_POST['livebbank_agency_id']);
}
```

### Passo 2: Cachear ApiKeys das Agências

```php
<?php
/**
 * Classe para gerenciar cache de ApiKeys
 */
class Livebbank_API_Client {
    
    private $api_base_url = 'https://api.livebbank.com.br'; // Substitua pela URL real
    private $cache_expiration = 3600; // 1 hora
    
    /**
     * Busca e cacheia todas as ApiKeys das agências
     * EXECUTAR UMA VEZ AO DIA VIA CRON
     */
    public function sync_agency_apikeys() {
        $response = wp_remote_get($this->api_base_url . '/api/client/list', [
            'headers' => [
                'Accept' => 'application/json',
                // TODO: Adicionar autenticação master para este endpoint
            ],
            'timeout' => 30
        ]);
        
        if (is_wp_error($response)) {
            error_log('Livebbank API Error: ' . $response->get_error_message());
            return false;
        }
        
        $body = json_decode(wp_remote_retrieve_body($response), true);
        
        if (!$body['success']) {
            error_log('Livebbank API Error: ' . $body['message']);
            return false;
        }
        
        // Cachear ApiKeys indexadas por agency_id
        $apikeys_by_agency = [];
        foreach ($body['data'] as $client) {
            $apikeys_by_agency[$client['realStateAgencyId']] = [
                'apiKey' => $client['apiKey'],
                'clientId' => $client['clientId'],
                'name' => $client['name'],
                'agencyName' => $client['agencyName'],
                'isActive' => $client['isActive']
            ];
        }
        
        // Salvar no transient (cache do WordPress)
        set_transient('livebbank_agency_apikeys', $apikeys_by_agency, DAY_IN_SECONDS);
        
        return true;
    }
    
    /**
     * Obtém a ApiKey de uma agência específica
     */
    public function get_agency_apikey($agency_id) {
        $apikeys = get_transient('livebbank_agency_apikeys');
        
        if (false === $apikeys) {
            // Cache expirou, sincronizar novamente
            $this->sync_agency_apikeys();
            $apikeys = get_transient('livebbank_agency_apikeys');
        }
        
        return $apikeys[$agency_id] ?? null;
    }
}

// Configurar CRON para sincronizar diariamente
add_action('livebbank_daily_sync', function() {
    $client = new Livebbank_API_Client();
    $client->sync_agency_apikeys();
});

if (!wp_next_scheduled('livebbank_daily_sync')) {
    wp_schedule_event(time(), 'daily', 'livebbank_daily_sync');
}
```

### Passo 3: Autenticar e Cachear JWT Token

```php
<?php
/**
 * Gerenciador de autenticação JWT
 */
class Livebbank_JWT_Manager {
    
    private $api_base_url = 'https://api.livebbank.com.br';
    
    /**
     * Autentica e obtém JWT token para uma agência
     * Token é cacheado no transient por 50 minutos (tokens expiram em 60)
     */
    public function get_jwt_token($agency_id) {
        // Verificar cache primeiro
        $cache_key = 'livebbank_jwt_' . $agency_id;
        $cached_token = get_transient($cache_key);
        
        if ($cached_token !== false) {
            return $cached_token;
        }
        
        // Buscar ApiKey da agência
        $api_client = new Livebbank_API_Client();
        $agency_data = $api_client->get_agency_apikey($agency_id);
        
        if (!$agency_data || !$agency_data['isActive']) {
            throw new Exception('Agência não encontrada ou inativa');
        }
        
        // Autenticar via ApiKey
        $response = wp_remote_post($this->api_base_url . '/api/client/auth/apikey', [
            'headers' => [
                'Content-Type' => 'application/json',
                'Accept' => 'application/json'
            ],
            'body' => json_encode([
                'apiKey' => $agency_data['apiKey']
            ]),
            'timeout' => 15
        ]);
        
        if (is_wp_error($response)) {
            throw new Exception('Erro ao autenticar: ' . $response->get_error_message());
        }
        
        $body = json_decode(wp_remote_retrieve_body($response), true);
        
        if (!$body['success']) {
            throw new Exception('Erro de autenticação: ' . $body['message']);
        }
        
        $token = $body['data']['accessToken'];
        
        // Cachear token por 50 minutos (expira em 60)
        set_transient($cache_key, $token, 50 * MINUTE_IN_SECONDS);
        
        return $token;
    }
    
    /**
     * Obtém JWT token para o usuário atual
     */
    public function get_token_for_current_user() {
        $user_id = get_current_user_id();
        if (!$user_id) {
            throw new Exception('Usuário não autenticado');
        }
        
        $agency_id = get_user_meta($user_id, 'livebbank_agency_id', true);
        if (!$agency_id) {
            throw new Exception('Usuário não está vinculado a nenhuma agência');
        }
        
        return $this->get_jwt_token($agency_id);
    }
}
```

### Passo 4: Fazer Requisições à API

```php
<?php
/**
 * Cliente para fazer chamadas à API
 */
class Livebbank_Scoring_Client {
    
    private $api_base_url = 'https://api.livebbank.com.br';
    private $jwt_manager;
    
    public function __construct() {
        $this->jwt_manager = new Livebbank_JWT_Manager();
    }
    
    /**
     * Solicita análise de score
     */
    public function solicitar_analise_score($dados_requisitante) {
        try {
            $token = $this->jwt_manager->get_token_for_current_user();
            
            $response = wp_remote_post($this->api_base_url . '/api/scoring/analise', [
                'headers' => [
                    'Authorization' => 'Bearer ' . $token,
                    'Content-Type' => 'application/json',
                    'Accept' => 'application/json'
                ],
                'body' => json_encode($dados_requisitante),
                'timeout' => 30
            ]);
            
            if (is_wp_error($response)) {
                throw new Exception('Erro na requisição: ' . $response->get_error_message());
            }
            
            $body = json_decode(wp_remote_retrieve_body($response), true);
            
            return $body;
            
        } catch (Exception $e) {
            return [
                'success' => false,
                'message' => $e->getMessage()
            ];
        }
    }
    
    /**
     * Consulta resultado de análise
     */
    public function consultar_analise($analise_id) {
        try {
            $token = $this->jwt_manager->get_token_for_current_user();
            
            $response = wp_remote_get(
                $this->api_base_url . '/api/scoring/analise/' . $analise_id,
                [
                    'headers' => [
                        'Authorization' => 'Bearer ' . $token,
                        'Accept' => 'application/json'
                    ],
                    'timeout' => 15
                ]
            );
            
            if (is_wp_error($response)) {
                throw new Exception('Erro na requisição: ' . $response->get_error_message());
            }
            
            return json_decode(wp_remote_retrieve_body($response), true);
            
        } catch (Exception $e) {
            return [
                'success' => false,
                'message' => $e->getMessage()
            ];
        }
    }
}
```

### Passo 5: Usar no WordPress (Shortcode ou Bloco)

```php
<?php
/**
 * Shortcode para formulário de análise de score
 * Uso: [livebbank_scoring_form]
 */
add_shortcode('livebbank_scoring_form', function() {
    if (!is_user_logged_in()) {
        return '<p>Você precisa estar logado para acessar este recurso.</p>';
    }
    
    ob_start();
    ?>
    <div id="livebbank-scoring-form">
        <h3>Solicitar Análise de Score</h3>
        <form id="scoring-form">
            <label>CPF do Requisitante:</label>
            <input type="text" name="cpf" required />
            
            <label>Nome Completo:</label>
            <input type="text" name="nome" required />
            
            <label>Email:</label>
            <input type="email" name="email" required />
            
            <button type="submit">Solicitar Análise</button>
        </form>
        
        <div id="scoring-result"></div>
    </div>
    
    <script>
    jQuery(document).ready(function($) {
        $('#scoring-form').on('submit', function(e) {
            e.preventDefault();
            
            $.ajax({
                url: ajaxurl,
                type: 'POST',
                data: {
                    action: 'livebbank_solicitar_analise',
                    nonce: '<?php echo wp_create_nonce("livebbank_scoring"); ?>',
                    cpf: $('[name="cpf"]').val(),
                    nome: $('[name="nome"]').val(),
                    email: $('[name="email"]').val()
                },
                success: function(response) {
                    if (response.success) {
                        $('#scoring-result').html(
                            '<div class="success">Análise solicitada com sucesso! ID: ' + 
                            response.data.id + '</div>'
                        );
                    } else {
                        $('#scoring-result').html(
                            '<div class="error">Erro: ' + response.message + '</div>'
                        );
                    }
                }
            });
        });
    });
    </script>
    <?php
    return ob_get_clean();
});

// AJAX Handler
add_action('wp_ajax_livebbank_solicitar_analise', function() {
    check_ajax_referer('livebbank_scoring', 'nonce');
    
    $client = new Livebbank_Scoring_Client();
    
    $resultado = $client->solicitar_analise_score([
        'tipoAnalise' => 1,
        'requisitantes' => [[
            'cpf' => sanitize_text_field($_POST['cpf']),
            'nome' => sanitize_text_field($_POST['nome']),
            'email' => sanitize_email($_POST['email'])
        ]]
    ]);
    
    wp_send_json($resultado);
});
```

## 🔒 Segurança

### 1. Validação no WordPress
```php
// Sempre validar que usuário tem agency_id
function livebbank_user_has_agency() {
    $agency_id = get_user_meta(get_current_user_id(), 'livebbank_agency_id', true);
    return !empty($agency_id);
}
```

### 2. Validação na API .NET
- ✅ Token JWT contém `agency_id`
- ✅ `[RequireAgency]` attribute valida presença do claim
- ✅ Controllers usam `this.GetAgencyId()` para isolar dados

### 3. Endpoint `/api/client/list`
**⚠️ IMPORTANTE**: Proteger este endpoint com:
- API Key master (diferente das ApiKeys das agências)
- IP Whitelist (apenas IP do servidor WordPress)
- Basic Auth

## 📊 Isolamento Multi-Tenant

### No Repository (Próximo passo)

Você precisará adicionar filtros nos repositories:

```csharp
// Exemplo: AnaliseScoreRepository
public async Task<AnaliseScore?> GetByIdAsync(long id, long agencyId)
{
    return await _context.Set<AnaliseScore>()
        .FirstOrDefaultAsync(a => 
            a.Id == id && 
            a.RealStateAgencyId == agencyId && // Isolamento!
            !a.IsDeleted);
}
```

## 🚀 Checklist de Implementação

### WordPress:
- [ ] Instalar plugin de integração
- [ ] Configurar user meta `livebbank_agency_id` para todos os usuários
- [ ] Executar sync inicial de ApiKeys
- [ ] Configurar CRON diário
- [ ] Testar autenticação e cache de tokens
- [ ] Implementar formulários/interfaces

### API .NET:
- [x] `[RequireAgency]` attribute criado
- [x] `GetAgencyId()` extension criado
- [x] Endpoint `/api/client/list` criado
- [ ] Proteger endpoint `/api/client/list`
- [ ] Adicionar `agencyId` nos métodos de repository
- [ ] Atualizar services para passar `agencyId`
- [ ] Testar isolamento multi-tenant

## 📝 Exemplo Completo de Uso

```php
<?php
// No WordPress, quando usuário está logado:
$user_id = get_current_user_id();
$agency_id = get_user_meta($user_id, 'livebbank_agency_id', true);

// WordPress obtém token JWT (com agency_id embutido)
$jwt_manager = new Livebbank_JWT_Manager();
$token = $jwt_manager->get_jwt_token($agency_id);

// WordPress faz chamada à API
$client = new Livebbank_Scoring_Client();
$resultado = $client->solicitar_analise_score($dados);

// API .NET:
// 1. Valida JWT token
// 2. Extrai agency_id do token (via [RequireAgency])
// 3. Garante que dados retornados são apenas da agência do token
// 4. Retorna resultado isolado
```

## ✅ Vantagens deste Modelo

1. **Um único WordPress** servindo todas as agências
2. **Cache eficiente** de tokens e ApiKeys
3. **Isolamento garantido** via JWT claims
4. **Segurança** - usuário nunca vê ou manipula ApiKeys
5. **Escalabilidade** - fácil adicionar novas agências
6. **Auditoria** - logs contêm agency_id e agency_name

## 🆘 Troubleshooting

### Token expirado
- WordPress automaticamente renova via cache (50min)
- Se falhar, busca novo token

### Usuário sem agency_id
- Retorna erro antes de chamar API
- Admin precisa configurar via user meta

### ApiKeys desatualizadas
- CRON sincroniza diariamente
- Pode forçar sync manual via WP-Admin
