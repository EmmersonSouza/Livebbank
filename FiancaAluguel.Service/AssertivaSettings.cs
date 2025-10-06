namespace FiancaAluguel.Service;

/// <summary>
/// Configurações para integração com a Assertiva
/// </summary>
public class AssertivaSettings
{
    /// <summary>
    /// URL base das APIs de dados (ex.: https://api.assertivasolucoes.com.br)
    /// </summary>
    public string? ApiBaseUrl { get; set; }

    /// <summary>
    /// URL base do servidor OAuth2 (ex.: https://api.assertivasolucoes.com.br/oauth2)
    /// </summary>
    public string? OAuthBaseUrl { get; set; }

    /// <summary>
    /// Caminho do endpoint de token (ex.: /v3/token)
    /// </summary>
    public string TokenPath { get; set; } = "/v3/token";

    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
}


