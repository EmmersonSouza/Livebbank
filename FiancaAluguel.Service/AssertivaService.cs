using FiancaAluguel.Models.Models.Scoring;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;


namespace FiancaAluguel.Service;

/// <summary>
/// Implementação do serviço de integração com a API da Assertiva Soluções
/// </summary>
public class AssertivaService : IAssertivaService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<AssertivaService> _logger;
    private readonly AssertivaSettings _settings;

    private string? _cachedAccessToken;
    private DateTimeOffset _tokenExpiresAtUtc;

    public AssertivaService(HttpClient httpClient, ILogger<AssertivaService> logger, IOptions<AssertivaSettings> settings)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
    }

    // Construtor auxiliar para compatibilidade com testes existentes
    public AssertivaService(HttpClient httpClient, ILogger<AssertivaService> logger)
        : this(httpClient, logger, Microsoft.Extensions.Options.Options.Create(new AssertivaSettings
        {
            ApiBaseUrl = "https://api.assertivasolucoes.com.br",
            OAuthBaseUrl = "https://api.assertivasolucoes.com.br/oauth2",
            TokenPath = "/v3/token"
        }))
    {
    }

    public async Task<string?> ObterAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(_cachedAccessToken) && DateTimeOffset.UtcNow < _tokenExpiresAtUtc)
        {
            return _cachedAccessToken;
        }

        if (string.IsNullOrWhiteSpace(_settings.ClientId) || string.IsNullOrWhiteSpace(_settings.ClientSecret))
        {
            _logger.LogError("Credenciais da Assertiva não configuradas (ClientId/ClientSecret)");
            return null;
        }

        var oauthBase = _settings.OAuthBaseUrl?.TrimEnd('/') ?? "https://api.assertivasolucoes.com.br/oauth2";
        var tokenEndpoint = oauthBase + (_settings.TokenPath ?? "/v3/token");

        // Basic Auth header with client_id:client_secret (base64)
        var basicBytes = Encoding.UTF8.GetBytes($"{_settings.ClientId}:{_settings.ClientSecret}");
        var basicBase64 = Convert.ToBase64String(basicBytes);

        using var request = new HttpRequestMessage(HttpMethod.Post, tokenEndpoint)
        {
            Content = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("grant_type", "client_credentials") })
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", basicBase64);

        try
        {
            var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Falha ao obter token Assertiva. Status {StatusCode}. Body: {Body}", response.StatusCode, error);
                return null;
            }

            using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
            var token = await JsonSerializer.DeserializeAsync<TokenResponseDto>(content, cancellationToken: cancellationToken);

            if (token == null || string.IsNullOrWhiteSpace(token.access_token))
            {
                _logger.LogWarning("Resposta de token inválida da Assertiva");
                return null;
            }

            _cachedAccessToken = token.access_token;
            var expiresInSec = token.expires_in > 0 ? token.expires_in : 60; // default 60s
            _tokenExpiresAtUtc = DateTimeOffset.UtcNow.AddSeconds(expiresInSec - 5); // renew slightly early
            return _cachedAccessToken;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao obter token OAuth2 da Assertiva");
            return null;
        }
    }

    public async Task<(JsonElement cadastro, JsonElement score)?> ConsultarPessoaFisicaMixAsync(string cpf, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            throw new ArgumentException("CPF não pode ser vazio", nameof(cpf));

        var token = await ObterAccessTokenAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var apiBase = _settings.ApiBaseUrl?.TrimEnd('/') ?? "https://api.assertivasolucoes.com.br";
        var endpoint = $"{apiBase}/mix-v3/pf/{cpf}";

        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("API Assertiva MIX PF erro {StatusCode} para CPF {Cpf}", response.StatusCode, cpf);
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (!doc.RootElement.TryGetProperty("resposta", out var resposta))
            return null;

        if (resposta.TryGetProperty("ocorrencias", out var ocorrencias))
        {
            var hasCadastro = ocorrencias.TryGetProperty("cadastro", out var cadastro);
            JsonElement score = default;
            var hasScoreWrapper = ocorrencias.TryGetProperty("score", out var scoreWrapper) && scoreWrapper.TryGetProperty("score", out score);
            if (hasCadastro && hasScoreWrapper)
            {
                return (cadastro, score);
            }
        }

        return null;
    }

    public async Task<(JsonElement cadastro, JsonElement score)?> ConsultarPessoaJuridicaMixAsync(string cnpj, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cnpj))
            throw new ArgumentException("CNPJ não pode ser vazio", nameof(cnpj));

        var token = await ObterAccessTokenAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var apiBase = _settings.ApiBaseUrl?.TrimEnd('/') ?? "https://api.assertivasolucoes.com.br";
        var endpoint = $"{apiBase}/mix-v3/pj/{cnpj}";

        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("API Assertiva MIX PJ erro {StatusCode} para CNPJ {Cnpj}", response.StatusCode, cnpj);
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (!doc.RootElement.TryGetProperty("resposta", out var resposta))
            return null;

        if (resposta.TryGetProperty("ocorrencias", out var ocorrencias))
        {
            var hasCadastro = ocorrencias.TryGetProperty("cadastro", out var cadastro);
            JsonElement score = default;
            var hasScoreWrapper = ocorrencias.TryGetProperty("score", out var scoreWrapper) && scoreWrapper.TryGetProperty("score", out score);
            if (hasCadastro && hasScoreWrapper)
            {
                return (cadastro, score);
            }
        }

        return null;
    }

    /// <summary>
    /// Consulta o score de um CPF na API da Assertiva
    /// </summary>
    public async Task<decimal?> ConsultarScoreCpfAsync(string cpf)
    {
        if (cpf == null)
            throw new ArgumentNullException(nameof(cpf));
        
        if (string.IsNullOrWhiteSpace(cpf))
            throw new ArgumentException("CPF não pode ser vazio", nameof(cpf));

        // Limpar CPF (remover pontos e traços)
        var cpfLimpo = cpf.Replace(".", "").Replace("-", "");

        if (!ValidarCpf(cpfLimpo))
            throw new ArgumentException("CPF inválido", nameof(cpf));

        try
        {
            _logger.LogInformation("Consultando score CPF: {Cpf}", cpfLimpo);

            // Em produção, fazer chamada real para API da Assertiva
            var result = await ConsultarScoreCpfApiAsync(cpfLimpo);
            if (result.HasValue)
                return result;

            // Fallback demonstrativo
            return ConsultarScoreCpfMockado(cpfLimpo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao consultar score CPF: {Cpf}", cpfLimpo);
            throw new Exception($"Erro ao consultar score CPF: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Consulta o score de um CNPJ na API da Assertiva
    /// </summary>
    public async Task<decimal?> ConsultarScoreCnpjAsync(string cnpj)
    {
        if (cnpj == null)
            throw new ArgumentNullException(nameof(cnpj));
        
        if (string.IsNullOrWhiteSpace(cnpj))
            throw new ArgumentException("CNPJ não pode ser vazio", nameof(cnpj));

        // Limpar CNPJ (remover pontos, barras e traços)
        var cnpjLimpo = cnpj.Replace(".", "").Replace("/", "").Replace("-", "");

        if (!ValidarCnpj(cnpjLimpo))
            throw new ArgumentException("CNPJ inválido", nameof(cnpj));

        try
        {
            _logger.LogInformation("Consultando score CNPJ: {Cnpj}", cnpjLimpo);

            // Em produção, fazer chamada real para API da Assertiva
            var result = await ConsultarScoreCnpjApiAsync(cnpjLimpo);
            if (result.HasValue)
                return result;

            // Fallback demonstrativo
            return ConsultarScoreCnpjMockado(cnpjLimpo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao consultar score CNPJ: {Cnpj}", cnpjLimpo);
            throw new Exception($"Erro ao consultar score CNPJ: {ex.Message}", ex);
        }
    }

    // Implementação mockada para demonstração
    private decimal? ConsultarScoreCpfMockado(string cpf)
    {
        // Simula diferentes scores baseados no CPF
        var ultimoDigito = cpf.Last() - '0';

        return ultimoDigito switch
        {
            0 or 1 => 450, // Score baixo
            2 or 3 => 550, // Score médio-baixo
            4 or 5 => 650, // Score médio-alto
            6 or 7 => 750, // Score alto
            8 or 9 => 800, // Score muito alto
            _ => 600       // Score médio
        };
    }

    private decimal? ConsultarScoreCnpjMockado(string cnpj)
    {
        // Simula diferentes scores baseados no CNPJ
        var ultimoDigito = cnpj.Last() - '0';

        return ultimoDigito switch
        {
            0 or 1 => 550, // Score baixo
            2 or 3 => 650, // Score médio-baixo
            4 or 5 => 750, // Score médio-alto
            6 or 7 => 850, // Score alto
            8 or 9 => 900, // Score muito alto
            _   => 700       // Score médio
        };
    }

    // Implementação real da API (comentada para demonstração)
    private async Task<decimal?> ConsultarScoreCpfApiAsync(string cpf)
    {
        var token = await ObterAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var apiBase = _settings.ApiBaseUrl?.TrimEnd('/') ?? "https://api.assertivasolucoes.com.br";
        var endpoint = $"{apiBase}/score/v3/pf/credito/{cpf}";

        var uri = new UriBuilder(endpoint)
        {
            Query = "idFinalidade=4" // conforme requisito
        }.Uri;

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _httpClient.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.Accepted)
        {
            // 202 - documento não localizado
            return null;
        }
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("API Assertiva retornou erro para CPF {Cpf}: {StatusCode}", cpf, response.StatusCode);
            return null;
        }

        // Parse somente o campo pontos em resposta.score.pontos
        await using var stream = await response.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        if (doc.RootElement.TryGetProperty("resposta", out var resposta) &&
            resposta.TryGetProperty("score", out var score) &&
            score.TryGetProperty("pontos", out var pontosElement) &&
            pontosElement.TryGetDecimal(out var pontos))
        {
            return pontos;
        }

        return null;
    }

    private async Task<decimal?> ConsultarScoreCnpjApiAsync(string cnpj)
    {
        var token = await ObterAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var apiBase = _settings.ApiBaseUrl?.TrimEnd('/') ?? "https://api.assertivasolucoes.com.br";
        var endpoint = $"{apiBase}/score/v3/pj/credito/{cnpj}";

        var uri = new UriBuilder(endpoint)
        {
            Query = "idFinalidade=4" // conforme requisito
        }.Uri;

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _httpClient.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.Accepted)
        {
            // 202 - documento não localizado
            return null;
        }
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("API Assertiva retornou erro para CNPJ {Cnpj}: {StatusCode}", cnpj, response.StatusCode);
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        if (doc.RootElement.TryGetProperty("resposta", out var resposta) &&
            resposta.TryGetProperty("score", out var score) &&
            score.TryGetProperty("pontos", out var pontosElement) &&
            pontosElement.TryGetDecimal(out var pontos))
        {
            return pontos;
        }

        return null;
    }

    // Classe para resposta da API da Assertiva
    // Mantido para referência, não utilizado na versão atual
    private class AssertivaScoreResponse
    {
        public decimal Score { get; set; }
        public string? Status { get; set; }
        public DateTime? DataConsulta { get; set; }
    }

    private sealed class TokenResponseDto
    {
        public string? access_token { get; set; }
        public string? token_type { get; set; }
        public int expires_in { get; set; }
        public string? scope { get; set; }
    }

    // Validações básicas
    private static bool ValidarCpf(string cpf)
    {
        // Implementação básica de validação de CPF
        return cpf.Length == 11 && cpf.All(char.IsDigit);
    }

    private static bool ValidarCnpj(string cnpj)
    {
        // Implementação básica de validação de CNPJ
        return cnpj.Length == 14 && cnpj.All(char.IsDigit);
    }
}
