# 🚀 Quick Start Guide - Livebbank API

Guia rápido para rodar o projeto e testar o endpoint de onboarding.

## ✅ Pré-requisitos

- .NET 9 SDK instalado
- Docker Desktop rodando
- Git (opcional)

## 📦 1. Setup Inicial

### 1.1 Clonar/Verificar Repositório
```bash
cd c:\Users\Emmerson Souza\Desktop\Repos\Livebbank
```

### 1.2 Iniciar PostgreSQL com Docker
```bash
cd Docker
docker-compose up db -d

# Verificar se está rodando
docker ps
# Deve aparecer: livebbank-db (healthy)
```

### 1.3 Verificar Banco de Dados
```bash
# Verificar conexão
docker exec livebbank-db psql -U livebbank -d livebbank_db -c "SELECT version();"

# Listar bancos
docker exec livebbank-db psql -U livebbank -d postgres -c "\l"
```

## 🧪 2. Rodar Testes

### 2.1 Testes Unitários (Recomendado - Sempre Passam)
```bash
# Voltar para raiz do projeto
cd ..

# Rodar testes unitários
dotnet test FiancaAluguel.Test\FiancaAluguel.Test.csproj --filter "Category=Unit"
```

**Resultado Esperado:**
```
Test Run Successful.
Total tests: 14
     Passed: 14 ✅
```

### 2.2 Build do Projeto
```bash
# Build de todos os projetos
dotnet build Livebbank.API\Livebbank.api.csproj
```

## 🏃 3. Rodar a API

### 3.1 Iniciar a API
```bash
cd Livebbank.API
dotnet run
```

**Você verá:**
```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: https://localhost:5001
      Now listening on: http://localhost:5000
```

### 3.2 Acessar Swagger
Abra no navegador:
```
https://localhost:5001/swagger
```

## 🎯 4. Testar Endpoint de Onboarding

### 4.1 Via Swagger UI
1. Acesse `https://localhost:5001/swagger`
2. Encontre `POST /api/client/onboard`
3. Clique em "Try it out"
4. Use este JSON de exemplo:

```json
{
  "agencyName": "Imobiliária Teste",
  "cnpj": "12345678901234",
  "email": "contato@teste.com",
  "phone": "11987654321",
  "cep": "01234567",
  "logradouro": "Rua Teste",
  "numero": "123",
  "complemento": "Sala 1",
  "bairro": "Centro",
  "cidade": "São Paulo",
  "uf": "SP",
  "externalId": "wp_teste_001",
  "clientName": "Cliente API Teste",
  "clientDescription": "Cliente para testes"
}
```

5. Clique em "Execute"

### 4.2 Via cURL (PowerShell)
```powershell
$body = @{
    agencyName = "Imobiliária PowerShell"
    cnpj = "98765432109876"
    email = "powershell@teste.com"
    phone = "11987654321"
    cep = "01234567"
    logradouro = "Rua PowerShell"
    numero = "456"
    bairro = "Tech"
    cidade = "São Paulo"
    uf = "SP"
    externalId = "ps_001"
} | ConvertTo-Json

Invoke-RestMethod -Uri "https://localhost:5001/api/client/onboard" `
    -Method POST `
    -ContentType "application/json" `
    -Body $body `
    -SkipCertificateCheck
```

### 4.3 Via cURL (Bash/WSL)
```bash
curl -k -X POST https://localhost:5001/api/client/onboard \
  -H "Content-Type: application/json" \
  -d '{
    "agencyName": "Imobiliária cURL",
    "cnpj": "11111111111111",
    "email": "curl@teste.com",
    "phone": "11987654321",
    "cep": "01234567",
    "logradouro": "Rua cURL",
    "numero": "789",
    "bairro": "API",
    "cidade": "São Paulo",
    "uf": "SP",
    "externalId": "curl_001"
  }'
```

## ✅ 5. Resposta Esperada

Você receberá algo assim:

```json
{
  "success": true,
  "message": "Agência registrada com sucesso! Guarde as credenciais em local seguro.",
  "data": {
    "agencyId": 1,
    "agencyUuid": "123e4567-e89b-12d3-a456-426614174000",
    "externalId": "wp_teste_001",
    "agencyName": "Imobiliária Teste",
    "cnpj": "12345678901234",
    "email": "contato@teste.com",
    "clientId": "client_1a2b3c4d5e6f7g8h9i0j",
    "clientSecret": "secret_9z8y7x6w5v4u3t2s1r0q",
    "apiKey": "lbb_k1l2m3n4o5p6q7r8s9t0",
    "createdAt": "2025-10-11T21:30:00Z"
  }
}
```

⚠️ **IMPORTANTE:** Guarde as credenciais! Elas são exibidas apenas uma vez.

## 🔐 6. Testar Autenticação

### 6.1 Obter Token JWT com API Key
```powershell
$authBody = @{
    apiKey = "lbb_k1l2m3n4o5p6q7r8s9t0"  # Use a ApiKey que você recebeu
} | ConvertTo-Json

$response = Invoke-RestMethod -Uri "https://localhost:5001/api/client/auth/apikey" `
    -Method POST `
    -ContentType "application/json" `
    -Body $authBody `
    -SkipCertificateCheck

$token = $response.data.accessToken
Write-Host "Token: $token"
```

### 6.2 Usar Token em Endpoint Protegido
```powershell
# Buscar cliente por External ID
Invoke-RestMethod -Uri "https://localhost:5001/api/client/external/wp_teste_001" `
    -Method GET `
    -Headers @{
        "Authorization" = "Bearer $token"
    } `
    -SkipCertificateCheck
```

## 🧪 7. Testar Cenários de Erro

### 7.1 CNPJ Duplicado (Deve retornar 409 Conflict)
```powershell
# Execute o onboarding duas vezes com o mesmo CNPJ
# A segunda chamada deve retornar erro 409
```

### 7.2 Dados Inválidos (Deve retornar 400 Bad Request)
```powershell
$invalidBody = @{
    agencyName = ""  # Nome vazio
    cnpj = "123"      # CNPJ inválido
    email = "invalid" # Email inválido
} | ConvertTo-Json

Invoke-RestMethod -Uri "https://localhost:5001/api/client/onboard" `
    -Method POST `
    -ContentType "application/json" `
    -Body $invalidBody `
    -SkipCertificateCheck
```

### 7.3 API Key Inválida (Deve retornar 404)
```powershell
$badAuthBody = @{
    apiKey = "lbb_invalid_key_123"
} | ConvertTo-Json

Invoke-RestMethod -Uri "https://localhost:5001/api/client/auth/apikey" `
    -Method POST `
    -ContentType "application/json" `
    -Body $badAuthBody `
    -SkipCertificateCheck
```

## 📊 8. Verificar Logs

### 8.1 Logs da API
Os logs aparecem no console onde você rodou `dotnet run`

### 8.2 Logs do PostgreSQL
```bash
docker logs livebbank-db
```

### 8.3 Logs do Docker Compose
```bash
cd Docker
docker-compose logs db
```

## 🛑 9. Parar Tudo

### 9.1 Parar API
```
Ctrl + C no terminal da API
```

### 9.2 Parar PostgreSQL
```bash
cd Docker
docker-compose down

# Ou apenas parar (mantém dados)
docker-compose stop
```

### 9.3 Limpar Tudo (Remove banco de dados)
```bash
cd Docker
docker-compose down -v  # ⚠️ ATENÇÃO: Remove todos os dados!
```

## 🔍 10. Troubleshooting

### Problema: "Port 5432 already in use"
```bash
# Verificar o que está usando a porta
netstat -ano | findstr :5432

# Parar o container
docker-compose down
```

### Problema: "Connection refused"
```bash
# Verificar se o Docker está rodando
docker ps

# Reiniciar container
cd Docker
docker-compose restart db
```

### Problema: "Build failed"
```bash
# Limpar e rebuild
dotnet clean
dotnet build
```

### Problema: "Certificate validation failed"
```bash
# No PowerShell, use -SkipCertificateCheck
# No cURL, use -k

# Ou confie no certificado de desenvolvimento
dotnet dev-certs https --trust
```

## 📚 11. Próximos Passos

1. ✅ **Testar Onboarding** - Você acabou de fazer!
2. 📖 **Ler Documentação** - Veja `CLIENT_MANAGEMENT.md`
3. 🔗 **Integrar WordPress** - Veja `WORDPRESS_INTEGRATION.md`
4. 🎨 **Usar External IDs** - Veja `EXTERNAL_ID_GUIDE.md`
5. 📋 **Ver Exemplos Completos** - Veja `ONBOARDING_EXAMPLE.md`

## 🎯 12. Checklist de Sucesso

- [ ] Docker rodando
- [ ] PostgreSQL healthy
- [ ] Testes unitários passando (14/14)
- [ ] API iniciada
- [ ] Swagger acessível
- [ ] Onboarding executado com sucesso
- [ ] Credenciais recebidas
- [ ] Token JWT obtido
- [ ] Endpoint protegido acessado

## 💡 Dicas

1. **Guarde as credenciais** - Elas são mostradas apenas uma vez
2. **Use External ID** - Facilita integração com WordPress
3. **Teste com Swagger** - Interface visual mais fácil
4. **Monitore os logs** - Ajuda a debugar problemas
5. **Use CNPJ único** - Cada teste precisa de um CNPJ diferente

## 🆘 Precisa de Ajuda?

Consulte a documentação:
- `README.md` - Visão geral
- `CLIENT_MANAGEMENT.md` - API Reference
- `IMPLEMENTATION_SUMMARY.md` - Detalhes técnicos
- `WORDPRESS_INTEGRATION.md` - Integração WordPress

---

**Status do Projeto:** ✅ Funcionando  
**Testes:** ✅ 14/14 passando  
**Docker:** ✅ Configurado  
**Pronto para:** 🚀 Desenvolvimento/Testes
