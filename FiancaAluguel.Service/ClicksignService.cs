using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FiancaAluguel.Service;

public class ClicksignService : IClicksignService
{
    private readonly HttpClient _http;
    private readonly ILogger<ClicksignService> _logger;
    private readonly ClicksignSettings _settings;

    public ClicksignService(HttpClient http, ILogger<ClicksignService> logger, IOptions<ClicksignSettings> settings)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
    }

    private void ApplyAuthHeaders()
    {
        _http.DefaultRequestHeaders.Remove("Authorization");
        if (!string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            _http.DefaultRequestHeaders.Add("Authorization", _settings.ApiKey);
        }
    }

    public async Task<string?> CriarEnvelopeAsync(string nome, CancellationToken ct = default)
    {
        ApplyAuthHeaders();
        var url = new Uri(new Uri(_settings.BaseUrl!.TrimEnd('/')), "/api/v3/envelopes");
        var body = JsonSerializer.Serialize(new
        {
            data = new
            {
                type = "envelopes",
                attributes = new { name = nome }
            }
        });

        var res = await _http.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/vnd.api+json"), ct);
        if (!res.IsSuccessStatusCode)
        {
            _logger.LogWarning("Clicksign criar envelope falhou: {Status}", res.StatusCode);
            return null;
        }
        using var stream = await res.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return doc.RootElement.GetProperty("data").GetProperty("id").GetString();
    }

    public async Task<string?> EnviarDocumentoPdfAsync(string envelopeId, string filename, byte[] pdfBytes, CancellationToken ct = default)
    {
        ApplyAuthHeaders();
        var url = new Uri(new Uri(_settings.BaseUrl!.TrimEnd('/')), $"/api/v3/envelopes/{envelopeId}/documents");
        var base64 = $"data:application/pdf;base64,{Convert.ToBase64String(pdfBytes)}";
        var body = JsonSerializer.Serialize(new
        {
            data = new
            {
                type = "documents",
                attributes = new { filename, content_base64 = base64 }
            }
        });
        var res = await _http.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/vnd.api+json"), ct);
        if (!res.IsSuccessStatusCode)
        {
            _logger.LogWarning("Clicksign adicionar documento falhou: {Status}", res.StatusCode);
            return null;
        }
        using var stream = await res.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return doc.RootElement.GetProperty("data").GetProperty("id").GetString();
    }

    public async Task<string?> AdicionarSignatarioAsync(string envelopeId, string nome, string email, CancellationToken ct = default)
    {
        ApplyAuthHeaders();
        var url = new Uri(new Uri(_settings.BaseUrl!.TrimEnd('/')), $"/api/v3/envelopes/{envelopeId}/signers");
        var body = JsonSerializer.Serialize(new
        {
            data = new
            {
                type = "signers",
                attributes = new { name = nome, email }
            }
        });
        var res = await _http.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/vnd.api+json"), ct);
        if (!res.IsSuccessStatusCode)
        {
            _logger.LogWarning("Clicksign adicionar signatario falhou: {Status}", res.StatusCode);
            return null;
        }
        using var stream = await res.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return doc.RootElement.GetProperty("data").GetProperty("id").GetString();
    }

    public async Task<bool> CriarRequisitoQualificacaoAsync(string envelopeId, string documentId, string signerId, string role, CancellationToken ct = default)
    {
        ApplyAuthHeaders();
        var url = new Uri(new Uri(_settings.BaseUrl!.TrimEnd('/')), $"/api/v3/envelopes/{envelopeId}/requirements");
        var body = JsonSerializer.Serialize(new
        {
            data = new
            {
                type = "requirements",
                attributes = new { action = "agree", role },
                relationships = new
                {
                    document = new { data = new { type = "documents", id = documentId } },
                    signer = new { data = new { type = "signers", id = signerId } }
                }
            }
        });
        var res = await _http.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/vnd.api+json"), ct);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> CriarRequisitoAutenticacaoAsync(string envelopeId, string documentId, string signerId, string auth, CancellationToken ct = default)
    {
        ApplyAuthHeaders();
        var url = new Uri(new Uri(_settings.BaseUrl!.TrimEnd('/')), $"/api/v3/envelopes/{envelopeId}/requirements");
        var body = JsonSerializer.Serialize(new
        {
            data = new
            {
                type = "requirements",
                attributes = new { action = "provide_evidence", auth },
                relationships = new
                {
                    document = new { data = new { type = "documents", id = documentId } },
                    signer = new { data = new { type = "signers", id = signerId } }
                }
            }
        });
        var res = await _http.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/vnd.api+json"), ct);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> AtivarEnvelopeAsync(string envelopeId, CancellationToken ct = default)
    {
        ApplyAuthHeaders();
        var url = new Uri(new Uri(_settings.BaseUrl!.TrimEnd('/')), $"/api/v3/envelopes/{envelopeId}");
        var body = JsonSerializer.Serialize(new
        {
            data = new
            {
                id = envelopeId,
                type = "envelopes",
                attributes = new { status = "running" }
            }
        });
        var res = await _http.PatchAsync(url, new StringContent(body, Encoding.UTF8, "application/vnd.api+json"), ct);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> DispararNotificacoesAsync(string envelopeId, CancellationToken ct = default)
    {
        ApplyAuthHeaders();
        var url = new Uri(new Uri(_settings.BaseUrl!.TrimEnd('/')), $"/api/v3/envelopes/{envelopeId}/notifications");
        var body = JsonSerializer.Serialize(new { data = new { type = "notifications", attributes = new { } } });
        var res = await _http.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/vnd.api+json"), ct);
        return res.IsSuccessStatusCode;
    }
}


