namespace FiancaAluguel.Models.Models.Auth;

public class ClientCredentialsResponse
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public long RealStateAgencyId { get; set; }
    public string AgencyName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
