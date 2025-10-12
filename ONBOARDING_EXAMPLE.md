# 🚀 Exemplo de Onboarding de Agência

## Fluxo Completo: Frontend → API

### ⭐ Endpoint Único de Onboarding

```
POST /api/client/onboard
```

**✅ Vantagens:**
- **Endpoint público** - não requer autenticação
- **Uma única chamada** - cria agência + credenciais API
- **Validação de CNPJ único** - evita duplicação
- **Transacional** - tudo ou nada (rollback automático em caso de erro)

---

## 📝 Exemplo WordPress

```php
<?php
/**
 * Função para registrar uma nova agência no sistema
 */
function livebbank_onboard_agency($agency_data) {
    $api_url = 'https://api.livebbank.com.br/api/client/onboard';
    
    // Dados da requisição
    $request_data = [
        'agencyName' => sanitize_text_field($agency_data['name']),
        'cnpj' => preg_replace('/\D/', '', $agency_data['cnpj']), // Remove máscara
        'email' => sanitize_email($agency_data['email']),
        'phone' => preg_replace('/\D/', '', $agency_data['phone']),
        'cep' => preg_replace('/\D/', '', $agency_data['cep']),
        'logradouro' => sanitize_text_field($agency_data['logradouro']),
        'numero' => sanitize_text_field($agency_data['numero']),
        'complemento' => sanitize_text_field($agency_data['complemento'] ?? ''),
        'bairro' => sanitize_text_field($agency_data['bairro']),
        'cidade' => sanitize_text_field($agency_data['cidade']),
        'uf' => strtoupper(sanitize_text_field($agency_data['uf'])),
        'clientName' => sanitize_text_field($agency_data['name']) . ' - API Client',
        'clientDescription' => 'Cliente API gerado automaticamente'
    ];
    
    // Fazer requisição
    $response = wp_remote_post($api_url, [
        'headers' => [
            'Content-Type' => 'application/json',
            'Accept' => 'application/json'
        ],
        'body' => json_encode($request_data),
        'timeout' => 30
    ]);
    
    // Tratar erros de conexão
    if (is_wp_error($response)) {
        return [
            'success' => false,
            'message' => 'Erro de conexão: ' . $response->get_error_message()
        ];
    }
    
    // Parse da resposta
    $body = json_decode(wp_remote_retrieve_body($response), true);
    
    // Verificar sucesso
    if (!$body['success']) {
        return [
            'success' => false,
            'message' => $body['message'] ?? 'Erro desconhecido',
            'errors' => $body['errors'] ?? []
        ];
    }
    
    // Salvar credenciais no WordPress
    $agency_credentials = [
        'agency_id' => $body['data']['agencyId'],
        'agency_uuid' => $body['data']['agencyUuid'],
        'agency_name' => $body['data']['agencyName'],
        'cnpj' => $body['data']['cnpj'],
        'client_id' => $body['data']['clientId'],
        'client_secret' => $body['data']['clientSecret'],
        'api_key' => $body['data']['apiKey'],
        'created_at' => $body['data']['createdAt']
    ];
    
    // Armazenar em option do WordPress (criptografado!)
    update_option('livebbank_agency_' . $body['data']['agencyId'], $agency_credentials);
    
    // Adicionar ao cache de ApiKeys
    $apikeys_cache = get_transient('livebbank_agency_apikeys') ?: [];
    $apikeys_cache[$body['data']['agencyId']] = [
        'apiKey' => $body['data']['apiKey'],
        'clientId' => $body['data']['clientId'],
        'name' => $body['data']['agencyName'],
        'isActive' => true
    ];
    set_transient('livebbank_agency_apikeys', $apikeys_cache, DAY_IN_SECONDS);
    
    return [
        'success' => true,
        'message' => 'Agência registrada com sucesso!',
        'data' => $agency_credentials
    ];
}

/**
 * Shortcode para formulário de registro
 * Uso: [livebbank_register_agency]
 */
add_shortcode('livebbank_register_agency', function() {
    ob_start();
    ?>
    <div id="livebbank-register-form">
        <h2>Cadastrar Nova Agência</h2>
        
        <form id="agency-registration-form">
            <h3>Dados da Agência</h3>
            
            <label>Nome da Agência *</label>
            <input type="text" name="name" required />
            
            <label>CNPJ *</label>
            <input type="text" name="cnpj" required maxlength="18" 
                   placeholder="00.000.000/0000-00" />
            
            <label>Email *</label>
            <input type="email" name="email" required />
            
            <label>Telefone *</label>
            <input type="text" name="phone" required 
                   placeholder="(11) 98765-4321" />
            
            <h3>Endereço</h3>
            
            <label>CEP *</label>
            <input type="text" name="cep" required maxlength="9" 
                   placeholder="01234-567" />
            
            <label>Logradouro *</label>
            <input type="text" name="logradouro" required />
            
            <label>Número *</label>
            <input type="text" name="numero" required />
            
            <label>Complemento</label>
            <input type="text" name="complemento" />
            
            <label>Bairro *</label>
            <input type="text" name="bairro" required />
            
            <label>Cidade *</label>
            <input type="text" name="cidade" required />
            
            <label>UF *</label>
            <input type="text" name="uf" required maxlength="2" 
                   placeholder="SP" />
            
            <button type="submit">Cadastrar Agência</button>
        </form>
        
        <div id="registration-result"></div>
        
        <!-- Modal de sucesso com credenciais -->
        <div id="credentials-modal" style="display:none;">
            <h2>✅ Agência Cadastrada com Sucesso!</h2>
            <div class="warning">
                ⚠️ <strong>IMPORTANTE:</strong> Copie e guarde estas credenciais em local seguro!
                Elas não serão exibidas novamente.
            </div>
            
            <div class="credentials-box">
                <h3>Dados da Agência</h3>
                <p><strong>ID:</strong> <span id="cred-agency-id"></span></p>
                <p><strong>Nome:</strong> <span id="cred-agency-name"></span></p>
                <p><strong>CNPJ:</strong> <span id="cred-cnpj"></span></p>
                
                <h3>Credenciais API</h3>
                <p><strong>Client ID:</strong><br><code id="cred-client-id"></code></p>
                <p><strong>Client Secret:</strong><br><code id="cred-client-secret"></code></p>
                <p><strong>API Key:</strong><br><code id="cred-api-key"></code></p>
                
                <button onclick="copyAllCredentials()">📋 Copiar Todas</button>
            </div>
        </div>
    </div>
    
    <script>
    jQuery(document).ready(function($) {
        // Máscaras de input
        $('[name="cnpj"]').mask('00.000.000/0000-00');
        $('[name="phone"]').mask('(00) 00000-0000');
        $('[name="cep"]').mask('00000-000');
        $('[name="uf"]').on('input', function() {
            this.value = this.value.toUpperCase();
        });
        
        // Buscar endereço por CEP
        $('[name="cep"]').on('blur', function() {
            const cep = $(this).val().replace(/\D/g, '');
            if (cep.length === 8) {
                $.getJSON('https://viacep.com.br/ws/' + cep + '/json/', function(data) {
                    if (!data.erro) {
                        $('[name="logradouro"]').val(data.logradouro);
                        $('[name="bairro"]').val(data.bairro);
                        $('[name="cidade"]').val(data.localidade);
                        $('[name="uf"]').val(data.uf);
                    }
                });
            }
        });
        
        // Submit do formulário
        $('#agency-registration-form').on('submit', function(e) {
            e.preventDefault();
            
            const formData = {};
            $(this).serializeArray().forEach(item => {
                formData[item.name] = item.value;
            });
            
            $('#registration-result').html('<p>Cadastrando agência...</p>');
            
            $.ajax({
                url: ajaxurl,
                type: 'POST',
                data: {
                    action: 'livebbank_register_agency',
                    nonce: '<?php echo wp_create_nonce("livebbank_register"); ?>',
                    agency_data: formData
                },
                success: function(response) {
                    if (response.success) {
                        // Mostrar modal com credenciais
                        $('#cred-agency-id').text(response.data.agency_id);
                        $('#cred-agency-name').text(response.data.agency_name);
                        $('#cred-cnpj').text(response.data.cnpj);
                        $('#cred-client-id').text(response.data.client_id);
                        $('#cred-client-secret').text(response.data.client_secret);
                        $('#cred-api-key').text(response.data.api_key);
                        
                        $('#credentials-modal').show();
                        $('#agency-registration-form').hide();
                    } else {
                        let errorMsg = '<div class="error">' + response.message;
                        if (response.errors && response.errors.length) {
                            errorMsg += '<ul>';
                            response.errors.forEach(err => {
                                errorMsg += '<li>' + err + '</li>';
                            });
                            errorMsg += '</ul>';
                        }
                        errorMsg += '</div>';
                        $('#registration-result').html(errorMsg);
                    }
                },
                error: function() {
                    $('#registration-result').html(
                        '<div class="error">Erro ao cadastrar agência. Tente novamente.</div>'
                    );
                }
            });
        });
    });
    
    function copyAllCredentials() {
        const credentials = `
Agência ID: ${$('#cred-agency-id').text()}
Nome: ${$('#cred-agency-name').text()}
CNPJ: ${$('#cred-cnpj').text()}

CLIENT ID:
${$('#cred-client-id').text()}

CLIENT SECRET:
${$('#cred-client-secret').text()}

API KEY:
${$('#cred-api-key').text()}
        `.trim();
        
        navigator.clipboard.writeText(credentials).then(() => {
            alert('✅ Credenciais copiadas para a área de transferência!');
        });
    }
    </script>
    
    <style>
    #livebbank-register-form label {
        display: block;
        margin-top: 10px;
        font-weight: bold;
    }
    #livebbank-register-form input {
        width: 100%;
        padding: 8px;
        margin-top: 4px;
    }
    #livebbank-register-form button {
        margin-top: 20px;
        padding: 10px 20px;
        background: #0073aa;
        color: white;
        border: none;
        cursor: pointer;
    }
    #credentials-modal {
        position: fixed;
        top: 50%;
        left: 50%;
        transform: translate(-50%, -50%);
        background: white;
        padding: 30px;
        border: 3px solid #0073aa;
        box-shadow: 0 0 20px rgba(0,0,0,0.3);
        max-width: 600px;
        z-index: 9999;
    }
    .warning {
        background: #fff3cd;
        border: 2px solid #ffc107;
        padding: 15px;
        margin: 15px 0;
    }
    .credentials-box code {
        background: #f0f0f0;
        padding: 5px;
        display: block;
        word-break: break-all;
        font-size: 12px;
    }
    </style>
    <?php
    return ob_get_clean();
});

// AJAX Handler
add_action('wp_ajax_livebbank_register_agency', function() {
    check_ajax_referer('livebbank_register', 'nonce');
    
    // Apenas admins podem registrar agências
    if (!current_user_can('manage_options')) {
        wp_send_json([
            'success' => false,
            'message' => 'Permissão negada'
        ]);
    }
    
    $result = livebbank_onboard_agency($_POST['agency_data']);
    wp_send_json($result);
});
```

---

## 🔄 Exemplo JavaScript (Fetch API)

```javascript
async function onboardAgency(agencyData) {
    try {
        const response = await fetch('https://api.livebbank.com.br/api/client/onboard', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'Accept': 'application/json'
            },
            body: JSON.stringify({
                agencyName: agencyData.name,
                cnpj: agencyData.cnpj.replace(/\D/g, ''), // Remove máscara
                email: agencyData.email,
                phone: agencyData.phone.replace(/\D/g, ''),
                cep: agencyData.cep.replace(/\D/g, ''),
                logradouro: agencyData.logradouro,
                numero: agencyData.numero,
                complemento: agencyData.complemento || '',
                bairro: agencyData.bairro,
                cidade: agencyData.cidade,
                uf: agencyData.uf.toUpperCase()
            })
        });

        const result = await response.json();

        if (!result.success) {
            throw new Error(result.message);
        }

        // Salvar credenciais localmente (localStorage ou backend)
        localStorage.setItem(
            `agency_${result.data.agencyId}`, 
            JSON.stringify(result.data)
        );

        return {
            success: true,
            data: result.data
        };

    } catch (error) {
        return {
            success: false,
            message: error.message
        };
    }
}

// Uso
const result = await onboardAgency({
    name: 'Imobiliária XYZ',
    cnpj: '12.345.678/0001-90',
    email: 'contato@xyz.com.br',
    phone: '(11) 98765-4321',
    cep: '01234-567',
    logradouro: 'Rua das Flores',
    numero: '123',
    bairro: 'Centro',
    cidade: 'São Paulo',
    uf: 'SP'
});

if (result.success) {
    console.log('Agência criada:', result.data.agencyId);
    console.log('API Key:', result.data.apiKey);
    // Mostrar modal com credenciais
} else {
    console.error('Erro:', result.message);
}
```

---

## 🎯 Fluxo Completo

```
1. Usuário preenche formulário no WordPress/Frontend
   ↓
2. WordPress/Frontend valida dados
   ↓
3. WordPress/Frontend chama: POST /api/client/onboard
   ↓
4. API .NET:
   - Valida CNPJ único
   - Cria RealStateAgency
   - Cria Client com credenciais
   - Retorna tudo em uma resposta
   ↓
5. WordPress/Frontend recebe:
   - agencyId
   - clientId, clientSecret, apiKey
   ↓
6. WordPress salva credenciais
   ↓
7. WordPress exibe credenciais ao usuário (UMA VEZ!)
   ↓
8. Usuário copia e guarda credenciais
   ↓
9. WordPress pode usar apiKey para autenticar
```

---

## ✅ Vantagens do Novo Endpoint

1. **Simplicidade** - Uma única chamada faz tudo
2. **Atômico** - Transação única (rollback automático)
3. **Seguro** - Valida CNPJ único antes de criar
4. **Público** - Não requer autenticação prévia
5. **Completo** - Retorna tudo necessário para começar a usar

---

## ⚠️ Considerações de Segurança

### Rate Limiting
Considere adicionar rate limiting para este endpoint:
- Máximo 5 registros por IP por hora
- CAPTCHA para prevenir bots

### Validação de CNPJ
O endpoint valida:
- ✅ CNPJ é único
- ✅ CNPJ tem 14 dígitos
- ⚠️ Não valida dígitos verificadores (implementar se necessário)

### Proteção contra Abuso
- Log de todas as tentativas de registro
- Alertas para múltiplas tentativas falhadas
- Possibilidade de whitelist de IPs
