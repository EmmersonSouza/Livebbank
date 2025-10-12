namespace FiancaAluguel.Models.Models.Auth;

/// <summary>
/// Response completa do onboarding de uma agência
/// Contém dados da agência criada + credenciais API
/// </summary>
public class AgencyOnboardingResponse
{
    // Dados da Agência
    public long AgencyId { get; set; }
    public Guid AgencyUuid { get; set; }
    public string? ExternalId { get; set; }
    public string AgencyName { get; set; } = string.Empty;
    public string Cnpj { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    // Credenciais API
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;

    // Metadados
    public DateTime CreatedAt { get; set; }
    
    // Mensagem importante
    public string WarningMessage { get; set; } = "⚠️ IMPORTANTE: Guarde estas credenciais em local seguro! Elas não serão exibidas novamente.";
}
